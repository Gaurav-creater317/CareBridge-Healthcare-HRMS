using CareBridge.HrmsService.Application.DTOs.Salary;
using CareBridge.HrmsService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.HrmsService.Controllers;

[ApiController]
[Route("api/hrms/salary-configuration")]
[Authorize(Roles = "Admin")]
public class SalaryConfigurationController : ControllerBase
{
    private readonly ISalarySetupService _salarySetupService;

    public SalaryConfigurationController(ISalarySetupService salarySetupService)
    {
        _salarySetupService = salarySetupService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(SalaryConfigurationDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SalaryConfigurationDto>> GetConfiguration(CancellationToken cancellationToken)
    {
        var result = await _salarySetupService.GetConfigurationAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPut]
    [ProducesResponseType(typeof(SalaryConfigurationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SalaryConfigurationDto>> UpdateConfiguration(
        [FromBody] UpdateSalaryConfigurationDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _salarySetupService.UpdateConfigurationAsync(request, cancellationToken);
        return Ok(updated);
    }
}
