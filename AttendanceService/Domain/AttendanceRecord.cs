namespace AttendanceService.Domain;

public class AttendanceRecord
{
    public Guid Id { get; private set; }
    public Guid EmployeeId { get; private set; }
    public DateTime CheckInTime { get; private set; }
    public DateTime? CheckOutTime { get; private set; }
    public AttendanceStatus Status { get; private set; }

    private AttendanceRecord() { }

    public static AttendanceRecord CheckIn(Guid employeeId)
    {
        if (employeeId == Guid.Empty)
            throw new ArgumentException("EmployeeId is required.");

        return new AttendanceRecord
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            CheckInTime = DateTime.UtcNow,
            Status = AttendanceStatus.Open
        };
    }

    public void CheckOut()
    {
        if (Status == AttendanceStatus.Closed)
            throw new InvalidOperationException("Already checked out.");

        CheckOutTime = DateTime.UtcNow;
        Status = AttendanceStatus.Closed;
    }
}