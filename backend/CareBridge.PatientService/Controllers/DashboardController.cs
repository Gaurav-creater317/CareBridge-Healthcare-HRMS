using CareBridge.PatientService.Application.DTOs;
using CareBridge.PatientService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.PatientService.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "Admin,FrontDesk")]
public class DashboardController : ControllerBase
{
    private readonly IPatientService _patientService;

    public DashboardController(IPatientService patientService)
    {
        _patientService = patientService;
    }

    [HttpGet("frontdesk")]
    [ProducesResponseType(typeof(FrontDeskDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FrontDeskDashboardDto>> GetFrontDeskDashboard(CancellationToken cancellationToken)
    {
        var dashboard = await _patientService.GetFrontDeskDashboardAsync(cancellationToken);
        return Ok(dashboard);
    }
}
