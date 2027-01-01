using CareBridge.IdentityService.Application.DTOs.Identity;
using CareBridge.IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.IdentityService.Controllers;

[ApiController]
[Route("api/providers")]
[Authorize]
public class ProvidersController : ControllerBase
{
    private readonly IUserManagementService _userManagementService;

    public ProvidersController(IUserManagementService userManagementService)
    {
        _userManagementService = userManagementService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ProviderDirectoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ProviderDirectoryDto>>> GetActiveProviders(CancellationToken cancellationToken)
    {
        var providers = await _userManagementService.GetActiveProvidersAsync(cancellationToken);
        return Ok(providers);
    }
}
