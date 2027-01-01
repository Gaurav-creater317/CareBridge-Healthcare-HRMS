using CareBridge.BillingService.Application.DTOs;
using CareBridge.BillingService.Application.Interfaces;
using CareBridge.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.BillingService.Controllers;

[ApiController]
[Route("api/preauthorizations")]
public class PreAuthorizationsController : ControllerBase
{
    private readonly IPreAuthorizationService _service;

    public PreAuthorizationsController(IPreAuthorizationService service)
    {
        _service = service;
    }

    [HttpPost]
    [Authorize(Roles = "Admin,FrontDesk,BillingStaff")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<ActionResult<PreAuthorizationResponseDto>> CreatePreAuthorization(
        [FromForm] CreatePreAuthorizationDto request,
        [FromForm] List<IFormFile>? supportingDocuments,
        CancellationToken cancellationToken)
    {
        var uploadedFiles = new List<UploadedFileDto>();
        var openedStreams = new List<Stream>();

        try
        {
            if (supportingDocuments is { Count: > 0 })
            {
                foreach (var file in supportingDocuments)
                {
                    var stream = file.OpenReadStream();
                    openedStreams.Add(stream);
                    uploadedFiles.Add(new UploadedFileDto
                    {
                        FileName = file.FileName,
                        ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                        Length = file.Length,
                        Content = stream
                    });
                }
            }

            var created = await _service.CreatePreAuthorizationAsync(request, uploadedFiles, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        finally
        {
            foreach (var stream in openedStreams)
            {
                await stream.DisposeAsync();
            }
        }
    }

    [HttpGet]
    [Authorize(Roles = "Admin,FrontDesk,BillingStaff")]
    public async Task<ActionResult<PagedResultDto<PreAuthorizationResponseDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] int? patientId = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _service.GetPreAuthorizationsAsync(page, pageSize, search, patientId, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,FrontDesk,BillingStaff")]
    public async Task<ActionResult<PreAuthorizationResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetPreAuthorizationByIdAsync(id, cancellationToken));
    }

    [HttpPut("{id:int}/approve")]
    [Authorize(Roles = "Admin,BillingStaff")]
    public async Task<ActionResult<PreAuthorizationResponseDto>> Approve(
        int id,
        [FromBody] PreAuthDecisionDto? request,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.ApproveAsync(id, request?.Notes, cancellationToken));
    }

    [HttpPut("{id:int}/deny")]
    [Authorize(Roles = "Admin,BillingStaff")]
    public async Task<ActionResult<PreAuthorizationResponseDto>> Deny(
        int id,
        [FromBody] PreAuthDecisionDto? request,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.DenyAsync(id, request?.Notes, cancellationToken));
    }

    [HttpGet("{id:int}/documents/{docId:int}")]
    [Authorize(Roles = "Admin,FrontDesk,BillingStaff")]
    public async Task<IActionResult> DownloadDocument(int id, int docId, CancellationToken cancellationToken)
    {
        var (stream, contentType, fileName) = await _service.DownloadDocumentAsync(id, docId, cancellationToken);
        return File(stream, contentType, fileName);
    }
}
