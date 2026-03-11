using MediatR;

namespace AttendanceService.Application.Commands;

// ─────────────────────────────────────────
// CQRS — Write side
// Command carries the intent to check in
// Returns the new AttendanceRecord Id
// ─────────────────────────────────────────
public record CheckInCommand(Guid EmployeeId) : IRequest<Guid>;

public record CheckOutCommand(Guid EmployeeId) : IRequest;