using CareBridge.HrmsService.Application.DTOs.Ml;
using CareBridge.HrmsService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.HrmsService.Controllers;

[ApiController]
[Route("api/hrms/ml")]
[Authorize(Roles = "Admin")]
public class AbsenteeismMlController : ControllerBase
{
    private readonly IAbsenteeismPredictionAppService _mlAppService;

    public AbsenteeismMlController(IAbsenteeismPredictionAppService mlAppService)
    {
        _mlAppService = mlAppService;
    }

    [HttpGet("overview")]
    [ProducesResponseType(typeof(MlOverviewResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MlOverviewResponseDto>> GetOverview(
        [FromQuery] string? department = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mlAppService.GetOverviewAsync(department, cancellationToken);
        return Ok(result);
    }

    [HttpPost("predict")]
    [ProducesResponseType(typeof(MlPredictResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<MlPredictResponseDto>> Predict(
        [FromBody] MlPredictRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var result = await _mlAppService.PredictAsync(request, cancellationToken);
        return Ok(result);
    }
}

[ApiController]
[Route("api/staffing-insights")]
[Authorize(Roles = "Admin,Doctor,Nurse,FrontDesk")]
public class StaffingInsightsController : ControllerBase
{
    private readonly IAbsenteeismPredictionAppService _mlAppService;

    public StaffingInsightsController(IAbsenteeismPredictionAppService mlAppService)
    {
        _mlAppService = mlAppService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(HealthcareStaffingInsightDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<HealthcareStaffingInsightDto>> GetAggregatedStaffingInsights(
        CancellationToken cancellationToken = default)
    {
        var result = await _mlAppService.GetAggregatedStaffingInsightsAsync(cancellationToken);
        return Ok(result);
    }
}
