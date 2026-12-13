using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.DTOs.PreAuthorization;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Application.Validators;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Services;

public class PreAuthorizationService : IPreAuthorizationService
{
    private readonly IPatientRepository _patientRepository;
    private readonly IPreAuthorizationRepository _preAuthorizationRepository;
    private readonly IFileStorageService _fileStorageService;

    public PreAuthorizationService(
        IPatientRepository patientRepository,
        IPreAuthorizationRepository preAuthorizationRepository,
        IFileStorageService fileStorageService)
    {
        _patientRepository = patientRepository;
        _preAuthorizationRepository = preAuthorizationRepository;
        _fileStorageService = fileStorageService;
    }

    public async Task<PreAuthorizationResponseDto> CreatePreAuthorizationAsync(
        CreatePreAuthorizationDto dto,
        IReadOnlyCollection<UploadedFileDto>? documents,
        CancellationToken cancellationToken = default)
    {
        PreAuthorizationValidator.Validate(dto, documents);

        var patient = await _patientRepository.GetByIdAsync(dto.PatientId, cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {dto.PatientId} was not found.");

        var normalizedPolicyNumber = dto.InsurancePolicyNumber.Trim();
        var insuranceDetail = await _preAuthorizationRepository.FindInsuranceAsync(
            patient.Id,
            normalizedPolicyNumber,
            cancellationToken);

        if (insuranceDetail is null)
        {
            insuranceDetail = new InsuranceDetail
            {
                PatientId = patient.Id,
                InsuranceProvider = dto.InsuranceProvider.Trim(),
                PolicyNumber = normalizedPolicyNumber,
                PolicyHolderName = dto.PolicyHolderName.Trim()
            };
            await _preAuthorizationRepository.AddInsuranceAsync(insuranceDetail, cancellationToken);
        }

        var requestNumber = await _preAuthorizationRepository.GenerateNextRequestNumberAsync(cancellationToken);

        var preAuth = new PreAuthorization
        {
            RequestNumber = requestNumber,
            PatientId = patient.Id,
            InsuranceDetailId = insuranceDetail.Id,
            RequestedProcedure = dto.RequestedProcedure.Trim(),
            ReasonForRequest = dto.ReasonForRequest.Trim(),
            EstimatedCost = dto.EstimatedCost,
            RequestDate = dto.RequestDate,
            Status = PreAuthorizationStatus.Pending,
            AdditionalNotes = string.IsNullOrWhiteSpace(dto.AdditionalNotes) ? null : dto.AdditionalNotes.Trim()
        };

        if (documents is { Count: > 0 })
        {
            foreach (var doc in documents)
            {
                var storedFileName = await _fileStorageService.SaveFileAsync(doc, cancellationToken);
                preAuth.Documents.Add(new PreAuthorizationDocument
                {
                    OriginalFileName = Path.GetFileName(doc.FileName),
                    StoredFileName = storedFileName,
                    ContentType = doc.ContentType,
                    FileSizeBytes = doc.Length
                });
            }
        }

        await _preAuthorizationRepository.AddAsync(preAuth, cancellationToken);

        var created = await _preAuthorizationRepository.GetByIdWithDetailsAsync(preAuth.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to load created pre-authorization.");

        return MapToResponse(created);
    }

    public async Task<PagedResultDto<PreAuthorizationResponseDto>> GetPreAuthorizationsAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        int? patientId = null,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 50);

        var (items, totalCount) = await _preAuthorizationRepository.GetPagedAsync(
            safePage,
            safePageSize,
            search?.Trim(),
            patientId,
            cancellationToken);

        return new PagedResultDto<PreAuthorizationResponseDto>
        {
            Items = items.Select(MapToResponse).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    public async Task<PreAuthorizationResponseDto> GetPreAuthorizationByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var preAuth = await _preAuthorizationRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Pre-authorization request with ID {id} was not found.");

        return MapToResponse(preAuth);
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> DownloadDocumentAsync(
        int preAuthorizationId,
        int documentId,
        CancellationToken cancellationToken = default)
    {
        var doc = await _preAuthorizationRepository.GetDocumentAsync(preAuthorizationId, documentId, cancellationToken)
            ?? throw new NotFoundException("Supporting document was not found.");

        var stream = await _fileStorageService.OpenReadAsync(doc.StoredFileName, cancellationToken);
        return (stream, doc.ContentType, doc.OriginalFileName);
    }

    private static PreAuthorizationResponseDto MapToResponse(PreAuthorization preAuth) => new()
    {
        Id = preAuth.Id,
        RequestNumber = preAuth.RequestNumber,
        PatientId = preAuth.PatientId,
        PatientCode = preAuth.Patient.PatientCode,
        PatientName = $"{preAuth.Patient.FirstName} {preAuth.Patient.LastName}".Trim(),
        InsuranceProvider = preAuth.InsuranceDetail.InsuranceProvider,
        InsurancePolicyNumber = preAuth.InsuranceDetail.PolicyNumber,
        PolicyHolderName = preAuth.InsuranceDetail.PolicyHolderName,
        RequestedProcedure = preAuth.RequestedProcedure,
        ReasonForRequest = preAuth.ReasonForRequest,
        EstimatedCost = preAuth.EstimatedCost,
        RequestDate = preAuth.RequestDate,
        Status = preAuth.Status.ToString(),
        AdditionalNotes = preAuth.AdditionalNotes,
        CreatedAt = preAuth.CreatedAt,
        Documents = preAuth.Documents.Select(d => new PreAuthorizationDocumentDto
        {
            Id = d.Id,
            OriginalFileName = d.OriginalFileName,
            ContentType = d.ContentType,
            FileSizeBytes = d.FileSizeBytes,
            CreatedAt = d.CreatedAt
        }).ToList()
    };
}
