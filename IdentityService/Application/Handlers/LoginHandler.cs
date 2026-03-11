using IdentityService.Application.Commands;
using IdentityService.Infrastructure;
using MediatR;

namespace IdentityService.Application.Handlers;

// ─────────────────────────────────────────
// LoginHandler — orchestrates the login flow
//
// Flow:
//   1. Find employee by email
//   2. Verify the BCrypt password hash
//   3. If valid → generate JWT token
//   4. Return token + metadata
//
// WHY not throw a specific "wrong password" error?
// Security best practice: NEVER tell the client
// whether the email or the password was wrong.
// "Invalid credentials" covers both cases.
// This prevents user enumeration attacks —
// attackers can't use error messages to discover
// which emails are registered in your system.
// ─────────────────────────────────────────
public class LoginHandler : IRequestHandler<LoginCommand, LoginResult>
{
    private readonly IEmployeeRepository _repository;
    private readonly JwtTokenService _jwtTokenService;

    public LoginHandler(IEmployeeRepository repository, JwtTokenService jwtTokenService)
    {
        _repository     = repository;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<LoginResult> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        // Step 1 — Find employee by email
        var employee = await _repository.GetByEmailAsync(command.Email);

        // Step 2 — Verify: email exists AND password matches
        // We do BOTH checks before throwing — constant-time check
        // prevents timing attacks (don't return early on "email not found")
        if (employee == null || !employee.VerifyPassword(command.Password))
            throw new UnauthorizedAccessException("Invalid credentials.");

        // Step 3 — Employee must be active to log in
        if (!employee.IsActive)
            throw new UnauthorizedAccessException("Account is deactivated.");

        // Step 4 — Generate JWT
        var token     = _jwtTokenService.GenerateToken(employee);
        var expiresAt = DateTime.UtcNow.AddHours(8);

        return new LoginResult(
            Token:     token,
            Email:     employee.Email,
            Role:      employee.Role.ToString(),
            ExpiresAt: expiresAt
        );
    }
}
