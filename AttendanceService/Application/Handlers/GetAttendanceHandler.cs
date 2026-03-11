using AttendanceService.Application.Queries;
using AttendanceService.Infrastructure;
using MediatR;

namespace AttendanceService.Application.Handlers;

// ─────────────────────────────────────────
// CQRS — Read side handler
// Pure query — no state change
// Maps domain objects to DTOs
// ─────────────────────────────────────────
public class GetAttendanceHandler : IRequestHandler<GetAttendanceQuery, List<AttendanceRecordDto>>
{
    private readonly IAttendanceRepository _repository;

    public GetAttendanceHandler(IAttendanceRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<AttendanceRecordDto>> Handle(GetAttendanceQuery query, CancellationToken cancellationToken)
    {
        var records = await _repository.GetByEmployeeIdAsync(query.EmployeeId);

        // Map domain objects to DTOs — never expose domain directly
        return records.Select(r => new AttendanceRecordDto(
            r.Id,
            r.EmployeeId,
            r.CheckInTime,
            r.CheckOutTime,
            r.Status
        )).ToList();
    }
}