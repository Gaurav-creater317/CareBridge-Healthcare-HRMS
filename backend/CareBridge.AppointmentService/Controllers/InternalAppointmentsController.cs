using CareBridge.AppointmentService.Application.DTOs;
using CareBridge.AppointmentService.Application.Interfaces;
using CareBridge.Shared.Security;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.AppointmentService.Controllers;

[ApiController]
[Route("api/internal/appointments")]
[ServiceFilter(typeof(InternalServiceAuthFilter))]
public class InternalAppointmentsController : ControllerBase
{
    private readonly IAppointmentAppService _service;

    public InternalAppointmentsController(IAppointmentAppService service)
    {
        _service = service;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AppointmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await _service.GetInternalByIdAsync(id, cancellationToken);
        return Ok(item);
    }

    [HttpGet("metrics")]
    [ProducesResponseType(typeof(AppointmentMetricsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AppointmentMetricsDto>> GetMetrics(CancellationToken cancellationToken)
    {
        var metrics = await _service.GetMetricsAsync(null, cancellationToken);
        return Ok(metrics);
    }
}
