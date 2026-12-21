using System.Security.Claims;
using HealthcareManagement.Application.DTOs.Payroll;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareManagement.API.Controllers;

[ApiController]
[Route("api/hrms/payroll")]
[Authorize(Roles = "Admin")]
public class PayrollController : ControllerBase
{
    private readonly IPayrollService _payrollService;

    public PayrollController(IPayrollService payrollService)
    {
        _payrollService = payrollService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<PayrollRunDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<PayrollRunDto>>> GetRuns(
        [FromQuery] int? year = null,
        [FromQuery] int? month = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _payrollService.GetPayrollRunsAsync(year, month, status, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PayrollRunDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PayrollRunDetailDto>> GetRunById(
        int id,
        [FromQuery] string? search = null,
        [FromQuery] int? departmentId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _payrollService.GetPayrollRunByIdAsync(id, search, departmentId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("generate")]
    [ProducesResponseType(typeof(PayrollRunDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PayrollRunDetailDto>> GeneratePayroll(
        [FromBody] GeneratePayrollDto request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var created = await _payrollService.GeneratePayrollAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetRunById), new { id = created.Summary.Id }, created);
    }

    [HttpPost("{id:int}/recalculate")]
    [ProducesResponseType(typeof(PayrollRunDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PayrollRunDetailDto>> RecalculateDraftPayroll(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var updated = await _payrollService.RecalculateDraftPayrollAsync(id, userId, cancellationToken);
        return Ok(updated);
    }

    [HttpPut("{id:int}/lock")]
    [ProducesResponseType(typeof(PayrollRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PayrollRunDto>> LockPayroll(int id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var updated = await _payrollService.LockPayrollAsync(id, userId, cancellationToken);
        return Ok(updated);
    }

    [HttpPut("{id:int}/approve")]
    [ProducesResponseType(typeof(PayrollRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PayrollRunDto>> ApprovePayroll(int id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var updated = await _payrollService.ApprovePayrollAsync(id, userId, cancellationToken);
        return Ok(updated);
    }

    [HttpPut("{id:int}/disburse")]
    [ProducesResponseType(typeof(PayrollRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PayrollRunDto>> DisbursePayroll(int id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var updated = await _payrollService.DisbursePayrollAsync(id, userId, cancellationToken);
        return Ok(updated);
    }

    [HttpGet("{id:int}/payslips")]
    [ProducesResponseType(typeof(List<PayslipDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PayslipDto>>> GetPayslipsForRun(
        int id,
        [FromQuery] string? search = null,
        [FromQuery] int? departmentId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _payrollService.GetPayslipsByRunIdAsync(id, search, departmentId, cancellationToken);
        return Ok(result);
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedException("Invalid authentication token.");
        }
        return userId;
    }
}
