namespace ReportingService.Domain;

// ─────────────────────────────────────────
// Domain Event — represents something that HAPPENED
// "A report generation failed"
//
// WHY a separate class?
// → Decouples what happened (domain) from HOW
//   it's transported (Kafka JSON payload)
// → If you switch from Kafka to RabbitMQ tomorrow,
//   this class doesn't change at all
// ─────────────────────────────────────────
public record ReportFailedEvent(
    Guid ReportId,
    Guid EmployeeId,
    int Month,
    int Year,
    string Reason,
    DateTime FailedAt
);
