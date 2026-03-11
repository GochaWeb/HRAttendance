using ReportingService.Domain;

namespace ReportingService.Infrastructure;

public interface IReportRepository
{
    Task AddReportAsync(Report report);
    Task UpdateReportAsync(Report report);
    Task<Report?> GetReportAsync(Guid reportId);
    Task SaveAttendanceDataAsync(AttendanceData data);
    Task<List<AttendanceData>> GetAttendanceDataAsync(Guid employeeId, int month, int year);
    Task<bool> EventAlreadyProcessedAsync(string eventId);
}