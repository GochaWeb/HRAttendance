namespace ReportingService.Domain;

// Same reasoning as AttendanceStatus enum.
// Saga states: Pending → Completed or Failed
public enum ReportStatus
{
    Pending,
    Completed,
    Failed
}
