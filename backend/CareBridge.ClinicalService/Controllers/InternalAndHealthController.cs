using CareBridge.ClinicalService.Application.DTOs;
using CareBridge.ClinicalService.Application.Interfaces;
using CareBridge.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.ClinicalService.Controllers;

[ApiController]
[Route("api/internal/clinical")]
[ServiceFilter(typeof(InternalServiceAuthFilter))]
public class InternalClinicalController : ControllerBase
{
    private readonly IEncounterAppService _encounterService;
    private readonly IClinicalRepository _repo;

    public InternalClinicalController(IEncounterAppService encounterService, IClinicalRepository repo)
    {
        _encounterService = encounterService;
        _repo = repo;
    }

    [HttpGet("encounters/{id:int}")]
    public async Task<ActionResult<EncounterResponseDto>> GetEncounter(int id, CancellationToken cancellationToken)
    {
        return Ok(await _encounterService.GetByIdAsync(id, null, cancellationToken));
    }

    [HttpGet("metrics")]
    public async Task<ActionResult<ClinicalMetricsDto>> GetMetrics(CancellationToken cancellationToken)
    {
        return Ok(await _repo.GetMetricsAsync(null, cancellationToken));
    }
}

[ApiController]
[Route("health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            service = "CareBridge.ClinicalService",
            status = "Healthy",
            port = 5104,
            timestampUtc = DateTime.UtcNow
        });
    }
}
