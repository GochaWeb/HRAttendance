namespace ReportingService.Application;

// ─────────────────────────────────────────
// WHY this interface exists here (Application layer)?
//
// The Saga Orchestrator (also in Application) needs
// to publish events — but it should NOT know HOW.
//
// This interface is the CONTRACT:
//   "I need something that can publish a message to a topic"
//
// The real implementation (KafkaProducer) lives in
// Infrastructure. DI wires them together at startup.
//
// This way if you replace Kafka with Azure Service Bus
// tomorrow → only Infrastructure changes, Saga stays clean.
// ─────────────────────────────────────────
public interface IEventPublisher
{
    // topic   → Kafka topic name, e.g. "ReportFailed"
    // key     → partition key (usually EmployeeId or ReportId)
    // payload → JSON string of the event
    Task PublishAsync(string topic, string key, string payload);
}
