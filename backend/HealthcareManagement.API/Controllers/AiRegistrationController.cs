using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.DTOs.PreAuthorization;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareManagement.API.Controllers;

[ApiController]
[Route("api/ai-registration")]
[Authorize(Roles = "FrontDesk")]
public class AiRegistrationController : ControllerBase
{
    private readonly IAiDocumentExtractorService _extractorService;

    public AiRegistrationController(IAiDocumentExtractorService extractorService)
    {
        _extractorService = extractorService;
    }

    [HttpPost("extract")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [ProducesResponseType(typeof(AiExtractResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AiExtractResponseDto>> ExtractPatientDetails(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationException("Please select a patient intake document to upload.");
        }

        await using var stream = file.OpenReadStream();
        var uploadedFile = new UploadedFileDto
        {
            FileName = file.FileName,
            ContentType = file.ContentType,
            Length = file.Length,
            Content = stream
        };

        var extracted = await _extractorService.ExtractPatientInfoAsync(uploadedFile, cancellationToken);
        return Ok(extracted);
    }
}
