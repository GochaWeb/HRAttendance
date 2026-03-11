namespace NotificationService.Messaging;

// ─────────────────────────────────────────
// This mirrors ReportingService's ReportFailedEvent.
//
// WHY duplicate it instead of sharing via Shared project?
// Microservices should be INDEPENDENT.
// Sharing domain types between services creates tight coupling —
// if ReportingService changes its event shape, it breaks
// NotificationService at compile time.
//
// The correct approach: each service owns its own copy.
// They stay in sync via the Kafka message CONTRACT (JSON shape),
// not via shared code. This is "schema compatibility".
// ─────────────────────────────────────────
public record ReportFailedEvent(
    Guid ReportId,
    Guid EmployeeId,
    int Month,
    int Year,
    string Reason,
    DateTime FailedAt
);
