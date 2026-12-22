using HealthcareManagement.Application.DTOs.Dashboard;
using HealthcareManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareManagement.API.Controllers;

[ApiController]
[Route("api/hrms/dashboard")]
[Authorize(Roles = "Admin")]
public class HrmsDashboardController : ControllerBase
{
    private readonly IHrmsDashboardService _hrmsDashboardService;

    public HrmsDashboardController(IHrmsDashboardService hrmsDashboardService)
    {
        _hrmsDashboardService = hrmsDashboardService;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(HrmsDashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<HrmsDashboardSummaryDto>> GetSummary(
        [FromQuery] DateOnly? date = null,
        CancellationToken cancellationToken = default)
    {
        var summary = await _hrmsDashboardService.GetSummaryAsync(date, cancellationToken);
        return Ok(summary);
    }
}
