using System.Security.Claims;
using CareBridge.AppointmentService.Application.DTOs;
using CareBridge.AppointmentService.Application.Interfaces;
using CareBridge.Shared.Exceptions;
using CareBridge.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.AppointmentService.Controllers;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentAppService _service;

    public AppointmentsController(IAppointmentAppService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Nurse")]
    [ProducesResponseType(typeof(PagedResultDto<AppointmentResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<AppointmentResponseDto>>> GetAppointments(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] DateOnly? date = null,
        [FromQuery] string? status = null,
        [FromQuery] int? doctorUserId = null,
        [FromQuery] int? patientId = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var (userId, role) = GetCurrentActor();
        var effectiveDoctorId = role.Equals("Doctor", StringComparison.OrdinalIgnoreCase) ? userId : doctorUserId;
        var result = await _service.GetAppointmentsAsync(page, pageSize, date, status, effectiveDoctorId, patientId, search, cancellationToken);
        return Ok(result);
    }

    [HttpGet("my")]
    [Authorize(Roles = "Doctor,Patient")]
    [ProducesResponseType(typeof(PagedResultDto<AppointmentResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<AppointmentResponseDto>>> GetMyAppointments(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var (userId, role) = GetCurrentActor();
        var result = await _service.GetMyAppointmentsAsync(userId, role, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("slots")]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Nurse,Patient")]
    [ProducesResponseType(typeof(List<DoctorSlotDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DoctorSlotDto>>> GetSlots(
        [FromQuery] int doctorUserId,
        [FromQuery] DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var slots = await _service.GetDoctorSlotsAsync(doctorUserId, date, cancellationToken);
        return Ok(slots);
    }

    [HttpGet("schedules")]
    [Authorize(Roles = "Admin,FrontDesk,Doctor")]
    [ProducesResponseType(typeof(List<DoctorScheduleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DoctorScheduleDto>>> GetSchedules(
        [FromQuery] int? doctorUserId = null,
        CancellationToken cancellationToken = default)
    {
        var (userId, role) = GetCurrentActor();
        var effectiveDoctorId = role.Equals("Doctor", StringComparison.OrdinalIgnoreCase) ? userId : doctorUserId;
        var schedules = await _service.GetSchedulesAsync(effectiveDoctorId, cancellationToken);
        return Ok(schedules);
    }

    [HttpPut("schedules")]
    [Authorize(Roles = "Admin,Doctor")]
    [ProducesResponseType(typeof(DoctorScheduleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DoctorScheduleDto>> UpsertSchedule(
        [FromBody] UpsertDoctorScheduleDto request,
        CancellationToken cancellationToken = default)
    {
        var (userId, role) = GetCurrentActor();
        if (role.Equals("Doctor", StringComparison.OrdinalIgnoreCase))
        {
            request.DoctorUserId = userId;
        }
        var updated = await _service.UpsertScheduleAsync(request, cancellationToken);
        return Ok(updated);
    }

    [HttpGet("metrics")]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Nurse")]
    [ProducesResponseType(typeof(AppointmentMetricsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AppointmentMetricsDto>> GetMetrics(CancellationToken cancellationToken)
    {
        var (userId, role) = GetCurrentActor();
        int? effectiveDoctorId = role.Equals("Doctor", StringComparison.OrdinalIgnoreCase) ? userId : null;
        var metrics = await _service.GetMetricsAsync(effectiveDoctorId, cancellationToken);
        return Ok(metrics);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Nurse,Patient")]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var (userId, role) = GetCurrentActor();
        var item = await _service.GetByIdAsync(id, userId, role, cancellationToken);
        return Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Patient")]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentResponseDto>> CreateAppointment(
        [FromBody] CreateAppointmentDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = GetCurrentActor();
        var created = await _service.CreateAsync(request, userId, role, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}/reschedule")]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Patient")]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AppointmentResponseDto>> Reschedule(
        int id,
        [FromBody] RescheduleAppointmentDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = GetCurrentActor();
        var updated = await _service.RescheduleAsync(id, request, userId, role, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin,FrontDesk,Doctor,Nurse,Patient")]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AppointmentResponseDto>> UpdateStatus(
        int id,
        [FromBody] UpdateAppointmentStatusDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = GetCurrentActor();
        var updated = await _service.UpdateStatusAsync(id, request, userId, role, cancellationToken);
        return Ok(updated);
    }

    private (int UserId, string Role) GetCurrentActor()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var roleClaim = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        if (!int.TryParse(idClaim, out var userId))
        {
            throw new UnauthorizedException("Invalid authentication token.");
        }
        return (userId, roleClaim);
    }
}
