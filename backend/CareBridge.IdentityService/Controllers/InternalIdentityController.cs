using CareBridge.Shared.Security;
using CareBridge.IdentityService.Application.DTOs.Identity;
using CareBridge.IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.IdentityService.Controllers;

[ApiController]
[Route("api/internal/identity")]
[ServiceFilter(typeof(InternalServiceAuthFilter))]
public class InternalIdentityController : ControllerBase
{
    private readonly IUserManagementService _userManagementService;

    public InternalIdentityController(IUserManagementService userManagementService)
    {
        _userManagementService = userManagementService;
    }

    [HttpGet("users/{id:int}")]
    [ProducesResponseType(typeof(InternalUserVerificationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InternalUserVerificationDto>> VerifyUser(
        int id,
        CancellationToken cancellationToken)
    {
        var user = await _userManagementService.GetInternalUserVerificationAsync(id, cancellationToken);
        return Ok(user);
    }

    [HttpGet("users/by-username/{username}")]
    [ProducesResponseType(typeof(InternalUserVerificationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InternalUserVerificationDto>> GetByUsername(
        string username,
        CancellationToken cancellationToken)
    {
        var user = await _userManagementService.GetInternalUserByUsernameAsync(username, cancellationToken);
        return Ok(user);
    }

    [HttpGet("users/by-role/{role}")]
    [ProducesResponseType(typeof(List<InternalUserVerificationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<InternalUserVerificationDto>>> GetByRole(
        string role,
        CancellationToken cancellationToken)
    {
        var users = await _userManagementService.GetInternalUsersByRoleAsync(role, cancellationToken);
        return Ok(users);
    }
}
