using CareBridge.HrmsService.Application.DTOs.Dashboard;
using CareBridge.HrmsService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.HrmsService.Controllers;

[ApiController]
[Route("api/hrms/dashboard")]
[Authorize(Roles = "Admin")]
public class HrmsDashboardController : ControllerBase
{
    private readonly IHrmsDashboardService _hrmsDashboardService;
    private readonly IHrmsAiAssistantService _hrmsAiAssistantService;

    public HrmsDashboardController(
        IHrmsDashboardService hrmsDashboardService,
        IHrmsAiAssistantService hrmsAiAssistantService)
    {
        _hrmsDashboardService = hrmsDashboardService;
        _hrmsAiAssistantService = hrmsAiAssistantService;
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

    [HttpPost("ai-insights")]
    [ProducesResponseType(typeof(HrmsAiInsightsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<HrmsAiInsightsResponseDto>> AnalyzeDashboard(
        [FromBody] HrmsAiInsightsRequestDto? request = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _hrmsAiAssistantService.AnalyzeDashboardAsync(
            request ?? new HrmsAiInsightsRequestDto(),
            cancellationToken);

        return Ok(result);
    }
}
