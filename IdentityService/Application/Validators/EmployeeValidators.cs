using FluentValidation;
using IdentityService.Application.Commands;

namespace IdentityService.Application.Validators;

// ─────────────────────────────────────────
// RegisterEmployeeCommandValidator
//
// Rules run BEFORE RegisterEmployeeHandler.
// If any rule fails → handler is never called.
// The ValidationBehavior pipeline throws ValidationException
// which the Global Error Handler formats as HTTP 400.
//
// AbstractValidator<T> is FluentValidation's base class.
// All rules are defined in the constructor using RuleFor().
// ─────────────────────────────────────────
public class RegisterEmployeeCommandValidator
    : AbstractValidator<RegisterEmployeeCommand>
{
    public RegisterEmployeeCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(200).WithMessage("Full name must be under 200 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            // FluentValidation's built-in RFC email check
            .EmailAddress().WithMessage("Must be a valid email address.")
            .MaximumLength(200);

        RuleFor(x => x.Department)
            .NotEmpty().WithMessage("Department is required.")
            .MaximumLength(100);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            // Minimum 8 chars — basic security requirement
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
            // Must contain a digit — stronger security
            .Matches("[0-9]").WithMessage("Password must contain at least one number.")
            // Must contain uppercase — common password policy
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.");
    }
}

// ─────────────────────────────────────────
// LoginCommandValidator
//
// Lightweight — just ensures fields are present.
// We don't validate format strictly here because
// the handler returns "Invalid credentials" regardless.
// ─────────────────────────────────────────
public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Must be a valid email address.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}
