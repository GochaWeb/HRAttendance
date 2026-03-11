using FluentValidation;
using MediatR;

namespace IdentityService.Application;

// ─────────────────────────────────────────
// MEDIATР PIPELINE BEHAVIOR — how it works:
//
// MediatR supports middleware via IPipelineBehavior<TRequest, TResponse>.
// When you call _mediator.Send(command), MediatR executes a chain:
//
//   [Behavior 1] → [Behavior 2] → ... → [Handler]
//
// This ValidationBehavior sits BEFORE every Handler.
// It intercepts the command, runs all registered validators,
// and either:
//   → Passes through to the Handler (if valid)
//   → Throws ValidationException (if invalid) — Handler never runs
//
// WHY this pattern?
// Without it, every Handler would need to manually call validation:
//   var result = await _validator.ValidateAsync(command);
//   if (!result.IsValid) throw new ...
// That's repetitive. With the pipeline, you write it ONCE.
//
// TRequest  = the Command type (e.g. RegisterEmployeeCommand)
// TResponse = what the Handler returns (e.g. Guid)
// ─────────────────────────────────────────
public class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    // MediatR + DI injects ALL validators registered for TRequest.
    // If you have 2 validators for the same command, both run.
    // If no validator is registered → collection is empty → passes through.
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // If no validators registered for this command → skip straight to Handler
        if (!_validators.Any())
            return await next();

        // Run ALL validators for this command in parallel
        var context = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        // Collect all failures from all validators
        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .ToList();

        // If any failures → throw. Handler is never called.
        // ValidationException carries a list of errors with:
        //   - PropertyName: "Email"
        //   - ErrorMessage: "Must be a valid email address"
        // The Global Error Handler (Phase 6) will format this as JSON.
        if (failures.Any())
            throw new ValidationException(failures);

        // All valid → continue to the Handler
        return await next();
    }
}
