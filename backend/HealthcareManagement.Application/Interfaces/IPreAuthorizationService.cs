using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.DTOs.PreAuthorization;

namespace HealthcareManagement.Application.Interfaces;

public interface IPreAuthorizationService
{
    Task<PreAuthorizationResponseDto> CreatePreAuthorizationAsync(
        CreatePreAuthorizationDto dto,
        IReadOnlyCollection<UploadedFileDto>? documents,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<PreAuthorizationResponseDto>> GetPreAuthorizationsAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        int? patientId = null,
        CancellationToken cancellationToken = default);

    Task<PreAuthorizationResponseDto> GetPreAuthorizationByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<(Stream Stream, string ContentType, string FileName)> DownloadDocumentAsync(
        int preAuthorizationId,
        int documentId,
        CancellationToken cancellationToken = default);
}
