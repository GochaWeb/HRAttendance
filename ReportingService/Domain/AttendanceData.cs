namespace ReportingService.Domain;

// ─────────────────────────────────────────
// This is the READ MODEL in CQRS
// ReportingService keeps its own copy of
// attendance data consumed from Kafka
// This is eventual consistency in action
// ─────────────────────────────────────────
public class AttendanceData
{
    public Guid Id { get; private set; }
    public Guid EmployeeId { get; private set; }
    public DateTime CheckInTime { get; private set; }
    public string EventId { get; private set; } = string.Empty;

    private AttendanceData() { }

    public static AttendanceData Create(Guid employeeId, DateTime checkInTime, string eventId)
    {
        return new AttendanceData
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            CheckInTime = checkInTime,
            EventId = eventId  // Used for idempotency check
        };
    }
}