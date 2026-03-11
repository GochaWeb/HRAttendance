using MediatR;

namespace IdentityService.Application.Commands;

// ─────────────────────────────────────────
// LoginCommand — CQRS write-side
//
// WHY a Command and not a Query?
// Login has a side effect — it could update
// LastLoginAt, log an audit event, etc.
// Commands are for actions that CHANGE state or
// trigger side effects. Queries only READ.
// ─────────────────────────────────────────
public record LoginCommand(
    string Email,
    string Password
) : IRequest<LoginResult>;

// ─────────────────────────────────────────
// LoginResult — what the handler returns
// A record makes it immutable — once created,
// the token string cannot be changed.
// ─────────────────────────────────────────
public record LoginResult(
    string Token,
    string Email,
    string Role,
    DateTime ExpiresAt
);
