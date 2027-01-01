using System.Security.Claims;
using CareBridge.IdentityService.Application.DTOs.Identity;
using CareBridge.Shared.Models;
using CareBridge.Shared.Exceptions;
using CareBridge.IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.IdentityService.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly IUserManagementService _userManagementService;

    public UsersController(IUserManagementService userManagementService)
    {
        _userManagementService = userManagementService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<UserSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<UserSummaryDto>>> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? role = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _userManagementService.GetUsersAsync(
            page,
            pageSize,
            search,
            role,
            isActive,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("roles")]
    [ProducesResponseType(typeof(List<RoleOptionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RoleOptionDto>>> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await _userManagementService.GetRolesAsync(cancellationToken);
        return Ok(roles);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserSummaryDto>> GetUserById(int id, CancellationToken cancellationToken)
    {
        var user = await _userManagementService.GetUserByIdAsync(id, cancellationToken);
        return Ok(user);
    }

    [HttpPost]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserSummaryDto>> CreateUser(
        [FromBody] CreateUserDto request,
        CancellationToken cancellationToken)
    {
        var actorUserId = GetCurrentUserId();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var created = await _userManagementService.CreateUserAsync(request, actorUserId, ipAddress, cancellationToken);
        return CreatedAtAction(nameof(GetUserById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserSummaryDto>> UpdateUser(
        int id,
        [FromBody] UpdateUserDto request,
        CancellationToken cancellationToken)
    {
        var actorUserId = GetCurrentUserId();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var updated = await _userManagementService.UpdateUserAsync(id, request, actorUserId, ipAddress, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserSummaryDto>> UpdateUserStatus(
        int id,
        [FromBody] UpdateUserStatusDto request,
        CancellationToken cancellationToken)
    {
        var actorUserId = GetCurrentUserId();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var updated = await _userManagementService.UpdateUserStatusAsync(id, request, actorUserId, ipAddress, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetPassword(
        int id,
        [FromBody] ResetUserPasswordDto request,
        CancellationToken cancellationToken)
    {
        var actorUserId = GetCurrentUserId();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        await _userManagementService.ResetPasswordAsync(id, request, actorUserId, ipAddress, cancellationToken);
        return NoContent();
    }

    [HttpGet("audit-logs")]
    [ProducesResponseType(typeof(PagedResultDto<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<AuditLogDto>>> GetAuditLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        [FromQuery] string? action = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var logs = await _userManagementService.GetAuditLogsAsync(page, pageSize, action, search, cancellationToken);
        return Ok(logs);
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
