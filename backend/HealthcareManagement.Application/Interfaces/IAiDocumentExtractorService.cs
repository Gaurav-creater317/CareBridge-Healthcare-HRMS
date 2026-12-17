using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.DTOs.PreAuthorization;

namespace HealthcareManagement.Application.Interfaces;

public interface IAiDocumentExtractorService
{
    Task<AiExtractResponseDto> ExtractPatientInfoAsync(
        UploadedFileDto document,
        CancellationToken cancellationToken = default);
}
