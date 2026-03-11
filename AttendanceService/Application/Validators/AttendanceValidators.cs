using AttendanceService.Application.Commands;
using FluentValidation;

namespace AttendanceService.Application.Validators;

public class CheckInCommandValidator : AbstractValidator<CheckInCommand>
{
    public CheckInCommandValidator()
    {
        RuleFor(x => x.EmployeeId)
            // Guid.Empty = "00000000-0000-0000-0000-000000000000"
            // This is the most common bug: client sends default Guid
            .NotEqual(Guid.Empty)
            .WithMessage("EmployeeId must be a valid non-empty GUID.");
    }
}

public class CheckOutCommandValidator : AbstractValidator<CheckOutCommand>
{
    public CheckOutCommandValidator()
    {
        RuleFor(x => x.EmployeeId)
            .NotEqual(Guid.Empty)
            .WithMessage("EmployeeId must be a valid non-empty GUID.");
    }
}
