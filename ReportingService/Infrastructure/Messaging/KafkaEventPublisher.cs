using Confluent.Kafka;
using ReportingService.Application;

namespace ReportingService.Infrastructure.Messaging;

// ─────────────────────────────────────────
// This is the IMPLEMENTATION of IEventPublisher
// It lives in Infrastructure — the only layer allowed
// to know about Confluent.Kafka
//
// Notice: ReportSagaOrchestrator never imports this class.
// It only knows IEventPublisher (the interface).
// DI injects this at runtime.
// ─────────────────────────────────────────
public class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaEventPublisher> _logger;

    public KafkaEventPublisher(
        IConfiguration configuration,
        ILogger<KafkaEventPublisher> logger)
    {
        _logger = logger;

        // ─────────────────────────────────────────
        // Producer config — same reliable settings
        // as the OutboxWorker in AttendanceService
        // Acks.All = wait for all replicas to confirm
        // ─────────────────────────────────────────
        var config = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"],
            Acks = Acks.All,
            MessageSendMaxRetries = 3,
            RetryBackoffMs = 1000
        };

        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    // ─────────────────────────────────────────
    // Implements IEventPublisher.PublishAsync
    // This is the ONLY method the Saga calls.
    // The Saga doesn't know it's Kafka under the hood.
    // ─────────────────────────────────────────
    public async Task PublishAsync(string topic, string key, string payload)
    {
        var message = new Message<string, string>
        {
            Key = key,
            Value = payload
        };

        var result = await _producer.ProduceAsync(topic, message);

        _logger.LogInformation(
            "Published event to topic {Topic} | Partition {Partition} | Offset {Offset}",
            topic,
            result.Partition.Value,
            result.Offset.Value);
    }

    // ─────────────────────────────────────────
    // Always dispose Kafka producer properly
    // Flushes any buffered messages before shutdown
    // ─────────────────────────────────────────
    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
