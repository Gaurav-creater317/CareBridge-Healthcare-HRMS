using System.Security.Claims;
using CareBridge.ClinicalService.Application.DTOs;
using CareBridge.ClinicalService.Application.Interfaces;
using CareBridge.Shared.Exceptions;
using CareBridge.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.ClinicalService.Controllers;

[ApiController]
[Route("api/encounters")]
[Authorize(Roles = "Admin,Doctor,Nurse")]
public class EncountersController : ControllerBase
{
    private readonly IEncounterAppService _service;
    private readonly IClinicalRepository _repo;

    public EncountersController(IEncounterAppService service, IClinicalRepository repo)
    {
        _service = service;
        _repo = repo;
    }

    [HttpGet("metrics")]
    public async Task<ActionResult<ClinicalMetricsDto>> GetMetrics(CancellationToken cancellationToken)
    {
        return Ok(await _repo.GetMetricsAsync(GetDoctorScopeUserId(), cancellationToken));
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<EncounterResponseDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] int? patientId = null,
        [FromQuery] int? providerUserId = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveProviderId = GetDoctorScopeUserId() ?? providerUserId;
        return Ok(await _service.GetEncountersAsync(page, pageSize, status, patientId, effectiveProviderId, search, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EncounterResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetByIdAsync(id, GetDoctorScopeUserId(), cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<EncounterResponseDto>> Create(
        [FromBody] CreateEncounterDto request,
        CancellationToken cancellationToken)
    {
        var doctorScope = GetDoctorScopeUserId();
        if (doctorScope.HasValue)
        {
            request.ProviderUserId = doctorScope.Value;
        }
        var created = await _service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<EncounterResponseDto>> UpdateStatus(
        int id,
        [FromBody] UpdateEncounterStatusDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.UpdateStatusAsync(id, request.Status, GetDoctorScopeUserId(), cancellationToken));
    }

    private int? GetDoctorScopeUserId()
    {
        if (!User.IsInRole("Doctor"))
        {
            return null;
        }
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idClaim, out var userId) ? userId : null;
    }
}

[ApiController]
[Route("api/vitals")]
public class VitalsController : ControllerBase
{
    private readonly IVitalAppService _service;

    public VitalsController(IVitalAppService service)
    {
        _service = service;
    }

    [HttpGet("encounter/{encounterId:int}")]
    [Authorize(Roles = "Admin,Doctor,Nurse")]
    public async Task<ActionResult<List<VitalResponseDto>>> GetByEncounter(int encounterId, CancellationToken cancellationToken)
    {
        var doctorScope = User.IsInRole("Doctor") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var docId)
            ? docId
            : (int?)null;
        return Ok(await _service.GetByEncounterAsync(encounterId, doctorScope, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Doctor,Nurse")]
    public async Task<ActionResult<VitalResponseDto>> RecordVital(
        [FromBody] RecordVitalDto request,
        CancellationToken cancellationToken)
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idClaim, out var userId))
        {
            throw new UnauthorizedException("Invalid authentication token.");
        }
        var fullName = User.FindFirstValue(ClaimTypes.GivenName) ?? User.FindFirstValue(ClaimTypes.Name) ?? "Clinician";
        var doctorScope = User.IsInRole("Doctor") ? userId : (int?)null;
        return Ok(await _service.RecordVitalAsync(request, userId, fullName, doctorScope, cancellationToken));
    }
}

[ApiController]
[Route("api/soap-notes")]
public class SoapNotesController : ControllerBase
{
    private readonly ISoapNoteAppService _service;

    public SoapNotesController(ISoapNoteAppService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Doctor,Nurse")]
    public async Task<ActionResult<PagedResultDto<SoapNoteResponseDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _service.GetAllAsync(page, pageSize, status, search, GetDoctorScopeUserId(), cancellationToken));
    }

    [HttpGet("my-summaries")]
    [Authorize(Roles = "Patient")]
    public async Task<ActionResult<List<PatientVisitSummaryDto>>> GetMySignedVisitSummaries(CancellationToken cancellationToken)
    {
        var (userId, _) = GetCurrentActor();
        return Ok(await _service.GetMySignedVisitSummariesAsync(userId, cancellationToken));
    }

    [HttpGet("encounter/{encounterId:int}")]
    [Authorize(Roles = "Admin,Doctor,Nurse")]
    public async Task<ActionResult<SoapNoteResponseDto>> GetByEncounter(int encounterId, CancellationToken cancellationToken)
    {
        var note = await _service.GetByEncounterAsync(encounterId, GetDoctorScopeUserId(), cancellationToken);
        return note is null ? NotFound() : Ok(note);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Doctor,Nurse")]
    public async Task<ActionResult<SoapNoteResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetByIdAsync(id, GetDoctorScopeUserId(), cancellationToken));
    }

    [HttpPost("draft")]
    [Authorize(Roles = "Doctor,Nurse")]
    public async Task<ActionResult<SoapNoteResponseDto>> SaveDraft(
        [FromBody] SaveSoapDraftDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.SaveDraftAsync(request, GetDoctorScopeUserId(), cancellationToken));
    }

    [HttpPost("{id:int}/sign")]
    [Authorize(Roles = "Doctor")]
    public async Task<ActionResult<SoapNoteResponseDto>> SignNote(int id, CancellationToken cancellationToken)
    {
        var (doctorUserId, doctorName) = GetCurrentActor();
        return Ok(await _service.SignAsync(id, doctorUserId, doctorName, cancellationToken));
    }

    [HttpPost("{id:int}/amendments")]
    [Authorize(Roles = "Doctor")]
    public async Task<ActionResult<SoapNoteResponseDto>> AddAmendment(
        int id,
        [FromBody] CreateSoapAmendmentDto request,
        CancellationToken cancellationToken)
    {
        var (doctorUserId, doctorName) = GetCurrentActor();
        return Ok(await _service.AddAmendmentAsync(id, request, doctorUserId, doctorName, cancellationToken));
    }

    private int? GetDoctorScopeUserId()
    {
        if (!User.IsInRole("Doctor"))
        {
            return null;
        }
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idClaim, out var userId) ? userId : null;
    }

    private (int UserId, string FullName) GetCurrentActor()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idClaim, out var userId))
        {
            throw new UnauthorizedException("Invalid authentication token.");
        }
        var name = User.FindFirstValue(ClaimTypes.GivenName) ?? User.FindFirstValue(ClaimTypes.Name) ?? "Doctor";
        return (userId, name);
    }
}

[ApiController]
[Route("api/prescriptions")]
public class PrescriptionsController : ControllerBase
{
    private readonly IPrescriptionAppService _service;

    public PrescriptionsController(IPrescriptionAppService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Doctor,Nurse")]
    public async Task<ActionResult<PagedResultDto<PrescriptionResponseDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] int? patientId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var doctorScope = User.IsInRole("Doctor") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var docId)
            ? docId
            : (int?)null;
        return Ok(await _service.GetAllAsync(page, pageSize, patientId, status, search, doctorScope, cancellationToken));
    }

    [HttpGet("my")]
    [Authorize(Roles = "Patient")]
    public async Task<ActionResult<PagedResultDto<PrescriptionResponseDto>>> GetMyPrescriptions(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idClaim, out var userId))
        {
            throw new UnauthorizedException("Invalid authentication token.");
        }
        return Ok(await _service.GetMyPrescriptionsAsync(userId, page, pageSize, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    public async Task<ActionResult<PrescriptionResponseDto>> Create(
        [FromBody] CreatePrescriptionDto request,
        CancellationToken cancellationToken)
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idClaim, out var doctorId))
        {
            throw new UnauthorizedException("Invalid authentication token.");
        }
        var doctorName = User.FindFirstValue(ClaimTypes.GivenName) ?? User.FindFirstValue(ClaimTypes.Name) ?? "Doctor";
        var created = await _service.CreateAsync(request, doctorId, doctorName, cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<ActionResult<PrescriptionResponseDto>> UpdateStatus(
        int id,
        [FromBody] UpdatePrescriptionStatusDto request,
        CancellationToken cancellationToken)
    {
        var doctorScope = User.IsInRole("Doctor") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var docId)
            ? docId
            : (int?)null;
        return Ok(await _service.UpdateStatusAsync(id, request.Status, doctorScope, cancellationToken));
    }
}
