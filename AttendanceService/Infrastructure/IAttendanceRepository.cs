using AttendanceService.Domain;

namespace AttendanceService.Infrastructure;

public interface IAttendanceRepository
{
    Task SaveCheckInWithOutboxAsync(AttendanceRecord record, OutboxEvent outboxEvent);
    Task<bool> HasOpenCheckInAsync(Guid employeeId);
    Task<AttendanceRecord?> GetOpenCheckInAsync(Guid employeeId);
    Task<List<AttendanceRecord>> GetByEmployeeIdAsync(Guid employeeId);
    Task UpdateAsync(AttendanceRecord record);
    Task<List<OutboxEvent>> GetUnprocessedOutboxEventsAsync();
    Task MarkOutboxEventProcessedAsync(Guid eventId);
}