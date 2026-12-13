using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.DTOs.PreAuthorization;
using HealthcareManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareManagement.API.Controllers;

[ApiController]
[Route("api/preauthorizations")]
[Authorize(Roles = "FrontDesk")]
public class PreAuthorizationsController : ControllerBase
{
    private readonly IPreAuthorizationService _preAuthorizationService;

    public PreAuthorizationsController(IPreAuthorizationService preAuthorizationService)
    {
        _preAuthorizationService = preAuthorizationService;
    }

    [HttpPost]
    [RequestSizeLimit(25 * 1024 * 1024)]
    [ProducesResponseType(typeof(PreAuthorizationResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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

            var created = await _preAuthorizationService.CreatePreAuthorizationAsync(
                request,
                uploadedFiles,
                cancellationToken);

            return CreatedAtAction(nameof(GetPreAuthorizationById), new { id = created.Id }, created);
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
    [ProducesResponseType(typeof(PagedResultDto<PreAuthorizationResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<PreAuthorizationResponseDto>>> GetPreAuthorizations(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] int? patientId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _preAuthorizationService.GetPreAuthorizationsAsync(
            page,
            pageSize,
            search,
            patientId,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PreAuthorizationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PreAuthorizationResponseDto>> GetPreAuthorizationById(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _preAuthorizationService.GetPreAuthorizationByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}/documents/{docId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadDocument(
        int id,
        int docId,
        CancellationToken cancellationToken)
    {
        var (stream, contentType, fileName) = await _preAuthorizationService.DownloadDocumentAsync(id, docId, cancellationToken);
        return File(stream, contentType, fileName);
    }
}
