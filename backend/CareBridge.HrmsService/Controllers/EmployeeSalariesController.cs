using CareBridge.HrmsService.Application.DTOs.Salary;
using CareBridge.HrmsService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.HrmsService.Controllers;

[ApiController]
[Route("api/hrms/employee-salaries")]
[Authorize(Roles = "Admin")]
public class EmployeeSalariesController : ControllerBase
{
    private readonly ISalarySetupService _salarySetupService;

    public EmployeeSalariesController(ISalarySetupService salarySetupService)
    {
        _salarySetupService = salarySetupService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<EmployeeSalaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<EmployeeSalaryDto>>> GetEmployeeSalaries(
        [FromQuery] string? search = null,
        [FromQuery] int? departmentId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _salarySetupService.GetEmployeeSalariesAsync(search, departmentId, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("{employeeId:int}")]
    [ProducesResponseType(typeof(EmployeeSalaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeSalaryDto>> UpdateEmployeeSalary(
        int employeeId,
        [FromBody] UpdateEmployeeSalaryDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _salarySetupService.UpdateEmployeeSalaryAsync(employeeId, request, cancellationToken);
        return Ok(updated);
    }
}
