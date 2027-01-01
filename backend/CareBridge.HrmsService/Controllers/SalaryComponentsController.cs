using CareBridge.HrmsService.Application.DTOs.Salary;
using CareBridge.HrmsService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.HrmsService.Controllers;

[ApiController]
[Route("api/hrms/salary-components")]
[Authorize(Roles = "Admin")]
public class SalaryComponentsController : ControllerBase
{
    private readonly ISalarySetupService _salarySetupService;

    public SalaryComponentsController(ISalarySetupService salarySetupService)
    {
        _salarySetupService = salarySetupService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<SalaryComponentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<SalaryComponentDto>>> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] string? componentType = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _salarySetupService.GetComponentsAsync(search, componentType, isActive, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(SalaryComponentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SalaryComponentDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _salarySetupService.GetComponentByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(SalaryComponentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SalaryComponentDto>> Create(
        [FromBody] CreateSalaryComponentDto request,
        CancellationToken cancellationToken)
    {
        var created = await _salarySetupService.CreateComponentAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(SalaryComponentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SalaryComponentDto>> Update(
        int id,
        [FromBody] UpdateSalaryComponentDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _salarySetupService.UpdateComponentAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(SalaryComponentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SalaryComponentDto>> UpdateStatus(
        int id,
        [FromBody] UpdateSalaryComponentStatusDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _salarySetupService.UpdateComponentStatusAsync(id, request, cancellationToken);
        return Ok(updated);
    }
}
