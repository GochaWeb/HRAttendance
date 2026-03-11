using AttendanceService.Application.Commands;
using AttendanceService.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceService.Controllers;

// ─────────────────────────────────────────
// [Authorize] at class level = ALL endpoints
// in this controller require a valid JWT token.
//
// If the client sends no token or an invalid/expired one:
//   → 401 Unauthorized (automatic, no code needed)
//
// The JWT middleware we configured in Program.cs
// intercepts the request, validates the token,
// and populates HttpContext.User with the claims.
// [Authorize] then just checks: is User authenticated?
// ─────────────────────────────────────────
[Authorize]
[ApiController]
[Route("api/attendance")]
public class AttendanceController : ControllerBase
{
    private readonly IMediator _mediator;

    public AttendanceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // POST /api/attendance/checkin
    // Any authenticated employee can check in
    [HttpPost("checkin")]
    public async Task<IActionResult> CheckIn([FromBody] CheckInRequest request)
    {
        var command  = new CheckInCommand(request.EmployeeId);
        var recordId = await _mediator.Send(command);
        return Ok(new { RecordId = recordId });
    }

    // POST /api/attendance/checkout
    [HttpPost("checkout")]
    public async Task<IActionResult> CheckOut([FromBody] CheckOutRequest request)
    {
        var command = new CheckOutCommand(request.EmployeeId);
        await _mediator.Send(command);
        return Ok(new { Message = "Checked out successfully." });
    }

    // GET /api/attendance/{employeeId}
    // CQRS — Read side, separate from write
    [HttpGet("{employeeId}")]
    public async Task<IActionResult> GetAttendance(Guid employeeId)
    {
        var query   = new GetAttendanceQuery(employeeId);
        var records = await _mediator.Send(query);
        return Ok(records);
    }
}

public record CheckInRequest(Guid EmployeeId);
public record CheckOutRequest(Guid EmployeeId);