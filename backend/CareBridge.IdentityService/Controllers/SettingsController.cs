using System.Security.Claims;
using CareBridge.IdentityService.Application.DTOs.Identity;
using CareBridge.Shared.Exceptions;
using CareBridge.IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.IdentityService.Controllers;

[ApiController]
[Route("api/settings")]
public class SettingsController : ControllerBase
{
    private readonly IPracticeSettingsService _practiceSettingsService;

    public SettingsController(IPracticeSettingsService practiceSettingsService)
    {
        _practiceSettingsService = practiceSettingsService;
    }

    [HttpGet("practice")]
    [Authorize(Roles = "Admin,Doctor")]
    [ProducesResponseType(typeof(PracticeSettingDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PracticeSettingDto>> GetPracticeSettings(CancellationToken cancellationToken)
    {
        var result = await _practiceSettingsService.GetPracticeSettingsAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPut("practice")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PracticeSettingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PracticeSettingDto>> UpdatePracticeSettings(
        [FromBody] UpdatePracticeSettingDto request,
        CancellationToken cancellationToken)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var actorUserId))
        {
            throw new UnauthorizedException("Invalid authentication token.");
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var updated = await _practiceSettingsService.UpdatePracticeSettingsAsync(
            request,
            actorUserId,
            ipAddress,
            cancellationToken);

        return Ok(updated);
    }
}
