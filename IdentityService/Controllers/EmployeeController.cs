using IdentityService.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers;

// ─────────────────────────────────────────
// EmployeeController — employee management
// (deactivate, update department, get by ID)
//
// Registration + Login moved to AuthController.
// ─────────────────────────────────────────
[Authorize]
[ApiController]
[Route("api/employees")]
public class EmployeeController : ControllerBase
{
    private readonly IEmployeeRepository _repository;

    public EmployeeController(IEmployeeRepository repository)
    {
        _repository = repository;
    }

    // GET /api/employees/{id}
    // Any authenticated user can look up an employee
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var employee = await _repository.GetByIdAsync(id);
        if (employee == null) return NotFound();

        return Ok(new
        {
            employee.Id,
            employee.FullName,
            employee.Email,
            employee.Department,
            employee.Role,
            employee.IsActive,
            employee.CreatedAt
        });
    }
}