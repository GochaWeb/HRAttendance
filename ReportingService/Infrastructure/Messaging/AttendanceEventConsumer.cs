using Confluent.Kafka;
using ReportingService.Domain;
using ReportingService.Infrastructure;
using System.Text.Json;

namespace ReportingService.Infrastructure.Messaging;

// ─────────────────────────────────────────
// Kafka Consumer — runs as background service
// Consumes EmployeeCheckedIn events
// Idempotent — checks eventId before saving
// Manual offset commit — no data loss
// ─────────────────────────────────────────
public class AttendanceEventConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AttendanceEventConsumer> _logger;
    private readonly IConfiguration _configuration;

    public AttendanceEventConsumer(
        IServiceScopeFactory scopeFactory,
        ILogger<AttendanceEventConsumer> logger,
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
            GroupId = "reporting-service-group",
            AutoOffsetReset = AutoOffsetReset.Earliest,

            // Manual commit — we control when offset is committed
            // This prevents data loss if consumer crashes
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe("EmployeeCheckedIn");

        _logger.LogInformation("AttendanceEventConsumer started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = consumer.Consume(TimeSpan.FromSeconds(1));
                if (result == null) continue;

                _logger.LogInformation(
                    "Consumed event from partition {Partition} offset {Offset}",
                    result.Partition.Value, result.Offset.Value);

                await ProcessEventAsync(result.Message.Value, result.Message.Key);

                // ─────────────────────────────────────────
                // Manual offset commit — only after
                // successful processing
                // This is at-least-once delivery
                // ─────────────────────────────────────────
                consumer.Commit(result);
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Kafka consume error.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing event.");
                // Don't commit — message will be redelivered
            }
        }

        consumer.Close();
    }

    private async Task ProcessEventAsync(string payload, string eventId)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IReportRepository>();

        // ─────────────────────────────────────────
        // Idempotency check
        // If we already processed this eventId — skip
        // Protects against duplicate delivery
        // ─────────────────────────────────────────
        var alreadyProcessed = await repository.EventAlreadyProcessedAsync(eventId);
        if (alreadyProcessed)
        {
            _logger.LogWarning("Duplicate event {EventId} — skipping.", eventId);
            return;
        }

        var data = JsonSerializer.Deserialize<CheckedInEventPayload>(payload);
        if (data == null) return;

        var attendanceData = AttendanceData.Create(
            data.EmployeeId,
            data.CheckInTime,
            eventId);

        await repository.SaveAttendanceDataAsync(attendanceData);

        _logger.LogInformation(
            "Saved attendance data for EmployeeId {EmployeeId}",
            data.EmployeeId);
    }
}

public record CheckedInEventPayload(
    Guid EmployeeId,
    DateTime CheckInTime,
    Guid RecordId
);