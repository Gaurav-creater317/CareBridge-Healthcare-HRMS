using System.Security.Claims;
using CareBridge.BillingService.Application.DTOs;
using CareBridge.BillingService.Application.Interfaces;
using CareBridge.Shared.Exceptions;
using CareBridge.Shared.Models;
using CareBridge.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.BillingService.Controllers;

[ApiController]
[Route("api/claims")]
[Authorize(Roles = "Admin,BillingStaff")]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claimService;

    public ClaimsController(IClaimService claimService)
    {
        _claimService = claimService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<ClaimResponseDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] int? patientId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _claimService.GetClaimsAsync(page, pageSize, patientId, status, search, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClaimResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _claimService.GetClaimByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<ClaimResponseDto>> Create(
        [FromBody] CreateClaimDto request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var created = await _claimService.CreateClaimAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/payments")]
    public async Task<ActionResult<ClaimResponseDto>> RecordPayment(
        int id,
        [FromBody] RecordPaymentDto request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        return Ok(await _claimService.RecordPaymentAsync(id, request, userId, cancellationToken));
    }

    [HttpPut("{id:int}/deny")]
    public async Task<ActionResult<ClaimResponseDto>> Deny(
        int id,
        [FromBody] DenyClaimDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await _claimService.DenyClaimAsync(id, request, cancellationToken));
    }

    private int GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId))
        {
            throw new UnauthorizedException("Invalid authentication token.");
        }
        return userId;
    }
}

[ApiController]
[Route("api/billing")]
public class BillingController : ControllerBase
{
    private readonly IClaimService _claimService;

    public BillingController(IClaimService claimService)
    {
        _claimService = claimService;
    }

    [HttpGet("summary")]
    [Authorize(Roles = "Admin,BillingStaff")]
    public async Task<ActionResult<BillingSummaryDto>> GetSummary(CancellationToken cancellationToken)
    {
        return Ok(await _claimService.GetSummaryAsync(cancellationToken));
    }

    [HttpGet("my-statements")]
    [Authorize(Roles = "Patient")]
    public async Task<ActionResult<PagedResultDto<ClaimResponseDto>>> GetMyStatements(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var userId))
        {
            throw new UnauthorizedException("Invalid authentication token.");
        }
        return Ok(await _claimService.GetMyStatementsAsync(userId, page, pageSize, cancellationToken));
    }
}

[ApiController]
[Route("api/internal/billing")]
[ServiceFilter(typeof(InternalServiceAuthFilter))]
public class InternalBillingController : ControllerBase
{
    private readonly IPreAuthorizationService _preAuthService;

    public InternalBillingController(IPreAuthorizationService preAuthService)
    {
        _preAuthService = preAuthService;
    }

    [HttpGet("preauth-counts")]
    public async Task<ActionResult<PreAuthCountsDto>> GetPreAuthCounts(CancellationToken cancellationToken)
    {
        return Ok(await _preAuthService.GetCountsAsync(cancellationToken));
    }
}

[ApiController]
[Route("health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            service = "CareBridge.BillingService",
            status = "Healthy",
            port = 5105,
            timestampUtc = DateTime.UtcNow
        });
    }
}
