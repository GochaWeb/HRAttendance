using IdentityService.Domain;
using MediatR;

namespace IdentityService.Application.Commands;

// ─────────────────────────────────────────
// RegisterEmployeeCommand — updated to include
// Password and Role so we can create a real
// authenticated user from day one.
//
// Password arrives as plain text — the Domain
// (Employee.Create) will hash it immediately.
// The plain text never touches the database.
// ─────────────────────────────────────────
public record RegisterEmployeeCommand(
    string FullName,
    string Email,
    string Department,
    string Password,
    EmployeeRole Role = EmployeeRole.Employee
) : IRequest<Guid>;