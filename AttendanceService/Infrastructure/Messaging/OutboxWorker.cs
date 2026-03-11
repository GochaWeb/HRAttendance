using AttendanceService.Infrastructure;
using Confluent.Kafka;

namespace AttendanceService.Infrastructure.Messaging;

// ─────────────────────────────────────────
// Background service — runs continuously
// Every 5 seconds it checks the outbox table
// Publishes unprocessed events to Kafka
// Marks them as processed after publishing
// This is the Outbox Pattern in action
// ─────────────────────────────────────────
public class OutboxWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IProducer<string, string> _kafkaProducer;
    private readonly ILogger<OutboxWorker> _logger;

    public OutboxWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxWorker> logger,
        IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        // ─────────────────────────────────────────
        // Kafka Producer setup
        // ─────────────────────────────────────────
        var producerConfig = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"],

            // Acks.All = wait for all replicas to confirm
            // This guarantees message is not lost
            Acks = Acks.All,

            // Retry up to 3 times if publish fails
            MessageSendMaxRetries = 3,

            // Wait between retries
            RetryBackoffMs = 1000
        };

        _kafkaProducer = new ProducerBuilder<string, string>(producerConfig).Build();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxWorker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOutboxEvents();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OutboxWorker error.");
            }

            // SCALING: Reduced from 5s to 500ms — worker checks 10x more often
            await Task.Delay(TimeSpan.FromMilliseconds(500), stoppingToken);
        }
    }

    private async Task ProcessOutboxEvents()
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAttendanceRepository>();

        // SCALING: GetUnprocessedOutboxEventsAsync should use .Take(500) in the query
        // so we never load all 50,000 events into memory at once — batch processing
        var events = await repository.GetUnprocessedOutboxEventsAsync();

        if (!events.Any()) return;

        // SCALING: Publish ALL events to Kafka in parallel — not one-by-one
        // IProducer<string,string> is thread-safe — safe to call from multiple tasks simultaneously
        var publishResults = await Task.WhenAll(
            events.Select(outboxEvent => TryPublishAsync(outboxEvent)));

        // Mark successfully published events as processed — done SEQUENTIALLY
        // DbContext is NOT thread-safe — parallel calls here would cause race conditions
        foreach (var (outboxEvent, success) in events.Zip(publishResults))
        {
            if (success)
                await repository.MarkOutboxEventProcessedAsync(outboxEvent.Id);
        }
    }

    // Publishes one event to Kafka — returns true on success, false on failure
    // Failures stay unprocessed and will be retried on the next cycle (at-least-once delivery)
    private async Task<bool> TryPublishAsync(OutboxEvent outboxEvent)
    {
        try
        {
            await _kafkaProducer.ProduceAsync(
                topic: outboxEvent.EventType,
                message: new Message<string, string>
                {
                    Key   = outboxEvent.Id.ToString(),
                    Value = outboxEvent.Payload
                });

            _logger.LogInformation(
                "Published outbox event {EventType} with id {EventId}",
                outboxEvent.EventType,
                outboxEvent.Id);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to publish outbox event {EventId}. Will retry.",
                outboxEvent.Id);
            return false;
        }
    }

    public override void Dispose()
    {
        _kafkaProducer.Dispose();
        base.Dispose();
    }
}