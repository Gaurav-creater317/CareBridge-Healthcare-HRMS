using CareBridge.PatientService.Application.DTOs;
using CareBridge.PatientService.Application.Interfaces;
using CareBridge.Shared.Security;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.PatientService.Controllers;

[ApiController]
[Route("api/internal/patients")]
[ServiceFilter(typeof(InternalServiceAuthFilter))]
public class InternalPatientsController : ControllerBase
{
    private readonly IPatientService _patientService;

    public InternalPatientsController(IPatientService patientService)
    {
        _patientService = patientService;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(InternalPatientDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InternalPatientDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var patient = await _patientService.GetInternalPatientAsync(id, cancellationToken);
        return Ok(patient);
    }

    [HttpGet("by-user/{userId:int}")]
    [ProducesResponseType(typeof(InternalPatientDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InternalPatientDto>> GetByUserId(int userId, CancellationToken cancellationToken)
    {
        var patient = await _patientService.GetInternalPatientByUserIdAsync(userId, cancellationToken);
        return Ok(patient);
    }

    [HttpPost("{id:int}/insurance")]
    [ProducesResponseType(typeof(InternalInsuranceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InternalInsuranceDto>> EnsureInsurance(
        int id,
        [FromBody] EnsureInsuranceRequestDto request,
        CancellationToken cancellationToken)
    {
        var insurance = await _patientService.EnsureInsuranceAsync(id, request, cancellationToken);
        return Ok(insurance);
    }

    [HttpGet("insurance/{insuranceId:int}")]
    [ProducesResponseType(typeof(InternalInsuranceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InternalInsuranceDto>> GetInsuranceById(int insuranceId, CancellationToken cancellationToken)
    {
        var dto = await _patientService.GetInsuranceByIdAsync(insuranceId, cancellationToken);
        return dto is null ? NotFound() : Ok(dto);
    }

    [HttpGet("metrics")]
    [ProducesResponseType(typeof(PatientMetricsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PatientMetricsDto>> GetMetrics(CancellationToken cancellationToken)
    {
        var metrics = await _patientService.GetMetricsAsync(cancellationToken);
        return Ok(metrics);
    }
}
