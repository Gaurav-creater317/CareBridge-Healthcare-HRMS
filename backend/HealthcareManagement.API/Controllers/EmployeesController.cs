using HealthcareManagement.Application.DTOs.Employee;
using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareManagement.API.Controllers;

[ApiController]
[Route("api/employees")]
[Authorize(Roles = "Admin")]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<EmployeeResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<EmployeeResponseDto>>> GetEmployees(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] int? departmentId = null,
        [FromQuery] EmploymentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _employeeService.GetEmployeesAsync(
            page,
            pageSize,
            search,
            departmentId,
            status,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("departments")]
    [ProducesResponseType(typeof(List<DepartmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DepartmentDto>>> GetDepartments(CancellationToken cancellationToken = default)
    {
        var departments = await _employeeService.GetDepartmentsAsync(cancellationToken);
        return Ok(departments);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeResponseDto>> GetEmployeeById(
        int id,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeService.GetEmployeeByIdAsync(id, cancellationToken);
        return Ok(employee);
    }

    [HttpPost]
    [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeResponseDto>> CreateEmployee(
        [FromBody] CreateEmployeeDto request,
        CancellationToken cancellationToken)
    {
        var created = await _employeeService.CreateEmployeeAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetEmployeeById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeResponseDto>> UpdateEmployee(
        int id,
        [FromBody] UpdateEmployeeDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _employeeService.UpdateEmployeeAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeResponseDto>> UpdateEmployeeStatus(
        int id,
        [FromBody] UpdateEmployeeStatusDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _employeeService.UpdateEmployeeStatusAsync(id, request, cancellationToken);
        return Ok(updated);
    }
}
