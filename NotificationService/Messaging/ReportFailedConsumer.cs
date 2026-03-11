using Confluent.Kafka;
using System.Text.Json;

namespace NotificationService.Messaging;

// ─────────────────────────────────────────
// Kafka Consumer — BackgroundService
//
// This is the ENTRY POINT of NotificationService.
// It listens to the "ReportFailed" Kafka topic.
// When ReportingService's saga fails and compensates,
// it publishes there. We consume it here.
//
// Full flow:
//   ReportSagaOrchestrator → CompensateAsync()
//     → Kafka topic "ReportFailed"
//       → ReportFailedConsumer.ExecuteAsync()  ← HERE
//         → Deserialize payload
//         → RabbitMqPublisher.Publish()
//           → RabbitMQ queue "notifications"
//             → (future) EmailSender / PushSender reads queue
//
// WHY BackgroundService?
// This runs FOREVER alongside the web app.
// It doesn't handle HTTP requests — it's a background loop.
// ─────────────────────────────────────────
public class ReportFailedConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReportFailedConsumer> _logger;
    private readonly IConfiguration _configuration;

    public ReportFailedConsumer(
        IServiceScopeFactory scopeFactory,
        ILogger<ReportFailedConsumer> logger,
        IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _configuration["Kafka:BootstrapServers"],
            GroupId          = "notification-service-group",
            AutoOffsetReset  = AutoOffsetReset.Earliest,

            // ─────────────────────────────────────────
            // Manual commit — same pattern as ReportingService.
            // We only commit AFTER successfully publishing to RabbitMQ.
            // If we crash between Kafka consume and RabbitMQ publish
            // → Kafka will redeliver the message on next restart.
            // This guarantees at-least-once delivery.
            // ─────────────────────────────────────────
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe("ReportFailed");

        _logger.LogInformation("ReportFailedConsumer started. Listening to topic 'ReportFailed'.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = consumer.Consume(TimeSpan.FromSeconds(1));
                if (result == null) continue;

                _logger.LogWarning(
                    "ReportFailed event received | Partition {P} | Offset {O}",
                    result.Partition.Value, result.Offset.Value);

                await ProcessAsync(result.Message.Value);

                // ─────────────────────────────────────────
                // Commit AFTER processing — at-least-once.
                // If ProcessAsync throws → offset is NOT committed
                // → Kafka redelivers this message on next cycle
                // ─────────────────────────────────────────
                consumer.Commit(result);
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Kafka consume error in ReportFailedConsumer.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process ReportFailed event. Will retry.");
                // No commit → Kafka redelivers
            }
        }

        consumer.Close();
    }

    private async Task ProcessAsync(string payload)
    {
        var ev = JsonSerializer.Deserialize<ReportFailedEvent>(payload);
        if (ev == null)
        {
            _logger.LogWarning("Received null/invalid ReportFailed payload. Skipping.");
            return;
        }

        // ─────────────────────────────────────────
        // Build a human-readable notification message.
        // In a real system this would be an email template,
        // push notification payload, or SMS body.
        // ─────────────────────────────────────────
        var notification = $"[ALERT] Report generation FAILED | " +
                           $"EmployeeId: {ev.EmployeeId} | " +
                           $"Period: {ev.Month}/{ev.Year} | " +
                           $"ReportId: {ev.ReportId} | " +
                           $"Reason: {ev.Reason} | " +
                           $"FailedAt: {ev.FailedAt:u}";

        // ─────────────────────────────────────────
        // Use a new scope per message — RabbitMqPublisher
        // is registered as Scoped (owns a channel).
        // We can't share a single channel across threads.
        // ─────────────────────────────────────────
        using var scope = _scopeFactory.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<RabbitMqPublisher>();

        publisher.Publish(notification);

        _logger.LogWarning(
            "Notification forwarded to RabbitMQ for EmployeeId {EmployeeId} | Report {ReportId}",
            ev.EmployeeId, ev.ReportId);

        await Task.CompletedTask;
    }
}
