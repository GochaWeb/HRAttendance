using AttendanceService.Domain;
using MediatR;

namespace AttendanceService.Application.Queries;

// ─────────────────────────────────────────
// CQRS — Read side
// Query never changes state
// It only reads and returns data
// ─────────────────────────────────────────
public record GetAttendanceQuery(Guid EmployeeId) : IRequest<List<AttendanceRecordDto>>;

// ─────────────────────────────────────────
// DTO — what we return to the client
// We never expose the Domain object directly
// ─────────────────────────────────────────
public record AttendanceRecordDto(
    Guid Id,
    Guid EmployeeId,
    DateTime CheckInTime,
    DateTime? CheckOutTime,
    AttendanceStatus Status
);