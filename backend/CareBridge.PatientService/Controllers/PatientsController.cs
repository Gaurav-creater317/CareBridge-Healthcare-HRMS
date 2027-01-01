using System.Security.Claims;
using CareBridge.PatientService.Application.DTOs;
using CareBridge.PatientService.Application.Interfaces;
using CareBridge.Shared.Exceptions;
using CareBridge.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.PatientService.Controllers;

[ApiController]
[Route("api/patients")]
public class PatientsController : ControllerBase
{
    private readonly IPatientService _patientService;

    public PatientsController(IPatientService patientService)
    {
        _patientService = patientService;
    }

    [HttpPost]
    [Authorize(Roles = "Admin,FrontDesk")]
    [ProducesResponseType(typeof(PatientResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PatientResponseDto>> CreatePatient(
        [FromBody] CreatePatientDto request,
        CancellationToken cancellationToken)
    {
        var created = await _patientService.CreatePatientAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetPatientById), new { id = created.Id }, created);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Nurse,BillingStaff")]
    [ProducesResponseType(typeof(PagedResultDto<PatientResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<PatientResponseDto>>> GetPatients(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] string? sortBy = "createdAt",
        [FromQuery] string? sortDir = "desc",
        CancellationToken cancellationToken = default)
    {
        var result = await _patientService.GetPatientsAsync(page, pageSize, search, status, sortBy, sortDir, cancellationToken);
        return Ok(result);
    }

    [HttpGet("search")]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Nurse,BillingStaff")]
    [ProducesResponseType(typeof(List<PatientResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PatientResponseDto>>> SearchPatients(
        [FromQuery] string query = "",
        CancellationToken cancellationToken = default)
    {
        var results = await _patientService.SearchPatientsAsync(query, cancellationToken);
        return Ok(results);
    }

    [HttpGet("me")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(PatientResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientResponseDto>> GetMyProfile(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var patient = await _patientService.GetMyPatientProfileAsync(userId, cancellationToken);
        return Ok(patient);
    }

    [HttpPut("me")]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(PatientResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PatientResponseDto>> UpdateMyProfile(
        [FromBody] UpdateMyPatientProfileDto request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var updated = await _patientService.UpdateMyPatientProfileAsync(userId, request, cancellationToken);
        return Ok(updated);
    }

    [HttpGet("metrics")]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Nurse,BillingStaff")]
    [ProducesResponseType(typeof(PatientMetricsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PatientMetricsDto>> GetMetrics(CancellationToken cancellationToken)
    {
        var metrics = await _patientService.GetMetricsAsync(cancellationToken);
        return Ok(metrics);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Nurse,BillingStaff")]
    [ProducesResponseType(typeof(PatientResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientResponseDto>> GetPatientById(
        int id,
        CancellationToken cancellationToken)
    {
        var patient = await _patientService.GetPatientByIdAsync(id, cancellationToken);
        return Ok(patient);
    }

    [HttpGet("{id:int}/summary")]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Nurse,BillingStaff")]
    [ProducesResponseType(typeof(PatientSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientSummaryDto>> GetPatientSummary(
        int id,
        CancellationToken cancellationToken)
    {
        var summary = await _patientService.GetPatientSummaryAsync(id, cancellationToken);
        return Ok(summary);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,FrontDesk")]
    [ProducesResponseType(typeof(PatientResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PatientResponseDto>> UpdatePatient(
        int id,
        [FromBody] UpdatePatientDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _patientService.UpdatePatientAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin,FrontDesk")]
    [ProducesResponseType(typeof(PatientResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientResponseDto>> UpdatePatientStatus(
        int id,
        [FromBody] UpdatePatientStatusDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _patientService.UpdatePatientStatusAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/link-user")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PatientResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PatientResponseDto>> LinkUser(
        int id,
        [FromBody] LinkPatientUserDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _patientService.LinkUserAsync(id, request.UserId, cancellationToken);
        return Ok(updated);
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId))
        {
            throw new UnauthorizedException("Invalid authentication token.");
        }
        return userId;
    }
}
