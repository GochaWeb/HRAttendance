using Microsoft.EntityFrameworkCore;
using ReportingService.Domain;

namespace ReportingService.Infrastructure;

public class ReportRepository : IReportRepository
{
    private readonly ReportingDbContext _context;

    public ReportRepository(ReportingDbContext context)
    {
        _context = context;
    }

    public async Task AddReportAsync(Report report)
    {
        await _context.Reports.AddAsync(report);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateReportAsync(Report report)
    {
        _context.Reports.Update(report);
        await _context.SaveChangesAsync();
    }

    public async Task<Report?> GetReportAsync(Guid reportId)
    {
        return await _context.Reports.FindAsync(reportId);
    }

    public async Task SaveAttendanceDataAsync(AttendanceData data)
    {
        await _context.AttendanceData.AddAsync(data);
        await _context.SaveChangesAsync();
    }

    public async Task<List<AttendanceData>> GetAttendanceDataAsync(
        Guid employeeId, int month, int year)
    {
        return await _context.AttendanceData
            .Where(a => a.EmployeeId == employeeId
                && a.CheckInTime.Month == month
                && a.CheckInTime.Year == year)
            .ToListAsync();
    }

    // ─────────────────────────────────────────
    // Idempotency check
    // EventId is unique — if it exists we already processed it
    // ─────────────────────────────────────────
    public async Task<bool> EventAlreadyProcessedAsync(string eventId)
    {
        return await _context.AttendanceData
            .AnyAsync(a => a.EventId == eventId);
    }
}