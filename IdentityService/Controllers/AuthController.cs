using IdentityService.Application.Commands;
using IdentityService.Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // POST /api/auth/login
    // → Returns JWT token if credentials are valid
    // The client then sends this token in every request:
    //   Authorization: Bearer eyJhbGci...
    // The controller is THIN — no business logic here.
    // It just dispatches to LoginHandler via MediatR.
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var command = new LoginCommand(request.Email, request.Password);
        var result  = await _mediator.Send(command);
        return Ok(result);
    }

    // POST /api/auth/register
    // Moved here from EmployeeController so all
    // auth-related endpoints live under /api/auth
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var command = new RegisterEmployeeCommand(
            FullName:   request.FullName,
            Email:      request.Email,
            Department: request.Department,
            Password:   request.Password,
            Role:       request.Role);

        var employeeId = await _mediator.Send(command);
        return CreatedAtAction(nameof(Register), new { id = employeeId }, new { Id = employeeId });
    }
}

public record LoginRequest(string Email, string Password);

public record RegisterRequest(
    string FullName,
    string Email,
    string Department,
    string Password,
    EmployeeRole Role = EmployeeRole.Employee);
