using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.DTOs.PreAuthorization;

namespace HealthcareManagement.Application.Interfaces;

/// <summary>
/// Abstraction for extracting structured patient demographic fields from uploaded documents.
/// Supports external AI/OCR providers when configured and a documented local fallback otherwise.
/// </summary>
public interface IAiDocumentExtractorService
{
    Task<AiExtractResponseDto> ExtractPatientInfoAsync(
        UploadedFileDto document,
        CancellationToken cancellationToken = default);
}
