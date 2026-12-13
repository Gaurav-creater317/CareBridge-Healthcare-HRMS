using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareManagement.API.Controllers;

[ApiController]
[Route("api/patients")]
[Authorize(Roles = "FrontDesk")]
public class PatientsController : ControllerBase
{
    private readonly IPatientService _patientService;

    public PatientsController(IPatientService patientService)
    {
        _patientService = patientService;
    }

    [HttpPost]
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
    [ProducesResponseType(typeof(PagedResultDto<PatientResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<PatientResponseDto>>> GetPatients(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = "createdAt",
        [FromQuery] string? sortDir = "desc",
        CancellationToken cancellationToken = default)
    {
        var result = await _patientService.GetPatientsAsync(page, pageSize, search, sortBy, sortDir, cancellationToken);
        return Ok(result);
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(List<PatientResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PatientResponseDto>>> SearchPatients(
        [FromQuery] string query = "",
        CancellationToken cancellationToken = default)
    {
        var results = await _patientService.SearchPatientsAsync(query, cancellationToken);
        return Ok(results);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PatientResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientResponseDto>> GetPatientById(
        int id,
        CancellationToken cancellationToken)
    {
        var patient = await _patientService.GetPatientByIdAsync(id, cancellationToken);
        return Ok(patient);
    }

    [HttpPut("{id:int}")]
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
}
