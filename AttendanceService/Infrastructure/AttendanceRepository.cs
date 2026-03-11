using AttendanceService.Domain;
using Microsoft.EntityFrameworkCore;

namespace AttendanceService.Infrastructure;

public class AttendanceRepository : IAttendanceRepository
{
    private readonly AttendanceDbContext _context;

    public AttendanceRepository(AttendanceDbContext context)
    {
        _context = context;
    }

    // ─────────────────────────────────────────
    // Outbox Pattern — the most important method
    // Saves AttendanceRecord AND OutboxEvent
    // in ONE database transaction
    // If anything fails — both are rolled back
    // Event is never lost, never duplicated
    // ─────────────────────────────────────────
    public async Task SaveCheckInWithOutboxAsync(AttendanceRecord record, OutboxEvent outboxEvent)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            await _context.AttendanceRecords.AddAsync(record);
            await _context.OutboxEvents.AddAsync(outboxEvent);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> HasOpenCheckInAsync(Guid employeeId)
    {
        return await _context.AttendanceRecords
            .Where(r => r.EmployeeId == employeeId && r.Status == AttendanceStatus.Open)
            .AnyAsync();
    }

    public async Task<AttendanceRecord?> GetOpenCheckInAsync(Guid employeeId)
    {
        return await _context.AttendanceRecords
            .Where(r => r.EmployeeId == employeeId && r.Status == AttendanceStatus.Open)
            .FirstOrDefaultAsync();
    }

    public async Task<List<AttendanceRecord>> GetByEmployeeIdAsync(Guid employeeId)
    {
        return await _context.AttendanceRecords
            .Where(r => r.EmployeeId == employeeId)
            .OrderByDescending(r => r.CheckInTime)
            .ToListAsync();
    }

    public async Task UpdateAsync(AttendanceRecord record)
    {
        _context.AttendanceRecords.Update(record);
        await _context.SaveChangesAsync();
    }

    public async Task<List<OutboxEvent>> GetUnprocessedOutboxEventsAsync()
    {
        return await _context.OutboxEvents
            .Where(e => !e.Processed)
            .OrderBy(e => e.CreatedAt)
            .Take(50)
            .ToListAsync();
    }

    public async Task MarkOutboxEventProcessedAsync(Guid eventId)
    {
        var outboxEvent = await _context.OutboxEvents.FindAsync(eventId);
        if (outboxEvent != null)
        {
            outboxEvent.MarkAsProcessed();
            await _context.SaveChangesAsync();
        }
    }
}