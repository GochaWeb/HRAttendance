namespace ReportingService.Domain;

public class Report
{
    public Guid Id { get; private set; }
    public Guid EmployeeId { get; private set; }
    public int Month { get; private set; }
    public int Year { get; private set; }
    public double TotalHoursWorked { get; private set; }
    public ReportStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Report() { }

    public static Report Create(Guid employeeId, int month, int year)
    {
        if (employeeId == Guid.Empty)
            throw new ArgumentException("EmployeeId is required.");

        return new Report
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            Month = month,
            Year = year,
            TotalHoursWorked = 0,
            Status = ReportStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void AddHours(double hours)
    {
        if (hours < 0)
            throw new ArgumentException("Hours cannot be negative.");

        TotalHoursWorked += hours;
    }

    public void MarkCompleted()
    {
        Status = ReportStatus.Completed;
    }

    public void MarkFailed()
    {
        Status = ReportStatus.Failed;
    }
}