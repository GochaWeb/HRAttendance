using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReportingService.Application.Sagas;

namespace ReportingService.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportController : ControllerBase
{
    private readonly ReportSagaOrchestrator _saga;

    public ReportController(ReportSagaOrchestrator saga)
    {
        _saga = saga;
    }

    // ─────────────────────────────────────────
    // [Authorize(Roles = "Manager,Admin")]
    //
    // This is RBAC (Role-Based Access Control).
    // Only tokens that contain:
    //   ClaimTypes.Role = "Manager"  OR
    //   ClaimTypes.Role = "Admin"
    // are allowed through.
    //
    // An Employee logging in with Role = Employee
    // will get 403 Forbidden here (not 401).
    //
    // 401 = not authenticated (no token / invalid token)
    // 403 = authenticated but not authorized (wrong role)
    // ─────────────────────────────────────────
    [Authorize(Roles = "Manager,Admin")]
    [HttpPost("generate")]
    public async Task<IActionResult> GenerateReport([FromBody] GenerateReportRequest request)
    {
        var reportId = await _saga.StartAsync(
            request.EmployeeId,
            request.Month,
            request.Year);

        return Ok(new { ReportId = reportId });
    }

    // GET /api/reports/{reportId}
    // All authenticated users can view a report
    [Authorize]
    [HttpGet("{reportId}")]
    public IActionResult GetReport(Guid reportId)
    {
        // Placeholder — wire to repository query if needed
        return Ok(new { ReportId = reportId, Status = "Query not yet implemented" });
    }
}

public record GenerateReportRequest(Guid EmployeeId, int Month, int Year);