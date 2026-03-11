using IdentityService.Application.Commands;
using IdentityService.Domain;
using IdentityService.Infrastructure;
using MediatR;

namespace IdentityService.Application.Handlers;

public class RegisterEmployeeHandler : IRequestHandler<RegisterEmployeeCommand, Guid>
{
    private readonly IEmployeeRepository _repository;

    public RegisterEmployeeHandler(IEmployeeRepository repository)
    {
        _repository = repository;
    }

    public async Task<Guid> Handle(RegisterEmployeeCommand command, CancellationToken cancellationToken)
    {
        // Step 1 — Email uniqueness check
        var exists = await _repository.ExistsByEmailAsync(command.Email);
        if (exists)
            throw new InvalidOperationException($"Employee with email {command.Email} already exists.");

        // Step 2 — Domain factory creates the aggregate
        // Plain password is hashed INSIDE Employee.Create()
        // This handler never sees the hash — encapsulation at its best
        var employee = Employee.Create(
            command.FullName,
            command.Email,
            command.Department,
            command.Password,
            command.Role);

        // Step 3 — Persist
        await _repository.AddAsync(employee);

        return employee.Id;
    }
}