using HealthcareManagement.Application.DTOs.Dashboard;
using HealthcareManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareManagement.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "FrontDesk")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("frontdesk")]
    [ProducesResponseType(typeof(FrontDeskDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FrontDeskDashboardDto>> GetFrontDeskDashboard(CancellationToken cancellationToken)
    {
        var dashboard = await _dashboardService.GetFrontDeskDashboardAsync(cancellationToken);
        return Ok(dashboard);
    }
}
