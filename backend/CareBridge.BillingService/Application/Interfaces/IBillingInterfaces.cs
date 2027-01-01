using CareBridge.BillingService.Application.DTOs;
using CareBridge.BillingService.Domain.Entities;
using CareBridge.Shared.Models;

namespace CareBridge.BillingService.Application.Interfaces;

public sealed record PatientLookupDto(int Id, string PatientCode, string FullName, string Status, int? UserId);

public sealed record InsuranceLookupDto(
    int Id,
    int PatientId,
    string PatientCode,
    string PatientName,
    string InsuranceProvider,
    string PolicyNumber,
    string PolicyHolderName);

public sealed record EncounterLookupDto(int Id, int PatientId);

public interface IPatientInternalClient
{
    Task<PatientLookupDto?> GetPatientByIdAsync(int patientId, CancellationToken cancellationToken = default);
    Task<PatientLookupDto?> GetPatientByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<InsuranceLookupDto?> EnsureInsuranceAsync(int patientId, string provider, string policyNumber, string policyHolderName, CancellationToken cancellationToken = default);
    Task<InsuranceLookupDto?> GetInsuranceByIdAsync(int insuranceId, CancellationToken cancellationToken = default);
}

public interface IClinicalInternalClient
{
    Task<EncounterLookupDto?> GetEncounterByIdAsync(int encounterId, CancellationToken cancellationToken = default);
}

public interface IFileStorageService
{
    Task<string> SaveFileAsync(UploadedFileDto file, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string storedFileName, CancellationToken cancellationToken = default);
}

public interface IBillingRepository
{
    Task<PreAuthorization?> GetPreAuthByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PreAuthorizationDocument?> GetDocumentAsync(int preAuthId, int documentId, CancellationToken cancellationToken = default);
    Task<(List<PreAuthorization> Items, int TotalCount)> GetPreAuthsPagedAsync(int page, int pageSize, string? search, int? patientId, CancellationToken cancellationToken = default);
    Task<string> GenerateNextPreAuthNumberAsync(CancellationToken cancellationToken = default);
    Task AddPreAuthAsync(PreAuthorization preAuth, CancellationToken cancellationToken = default);
    Task UpdatePreAuthAsync(PreAuthorization preAuth, CancellationToken cancellationToken = default);
    Task<(int PendingCount, int TotalCount)> GetPreAuthCountsAsync(CancellationToken cancellationToken = default);

    Task<Claim?> GetClaimByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<(List<Claim> Items, int TotalCount)> GetClaimsPagedAsync(int page, int pageSize, int? patientId, string? status, string? search, CancellationToken cancellationToken = default);
    Task<string> GenerateNextClaimNumberAsync(CancellationToken cancellationToken = default);
    Task AddClaimAsync(Claim claim, CancellationToken cancellationToken = default);
    Task AddPaymentAndUpdateClaimAsync(Payment payment, Claim claim, CancellationToken cancellationToken = default);
    Task UpdateClaimAsync(Claim claim, CancellationToken cancellationToken = default);
    Task<BillingSummaryDto> GetBillingSummaryAsync(CancellationToken cancellationToken = default);
}

public interface IPreAuthorizationService
{
    Task<PreAuthorizationResponseDto> CreatePreAuthorizationAsync(CreatePreAuthorizationDto dto, IReadOnlyCollection<UploadedFileDto>? documents, CancellationToken cancellationToken = default);
    Task<PagedResultDto<PreAuthorizationResponseDto>> GetPreAuthorizationsAsync(int page = 1, int pageSize = 10, string? search = null, int? patientId = null, CancellationToken cancellationToken = default);
    Task<PreAuthorizationResponseDto> GetPreAuthorizationByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PreAuthorizationResponseDto> ApproveAsync(int id, string? notes, CancellationToken cancellationToken = default);
    Task<PreAuthorizationResponseDto> DenyAsync(int id, string? notes, CancellationToken cancellationToken = default);
    Task<(Stream Stream, string ContentType, string FileName)> DownloadDocumentAsync(int preAuthorizationId, int documentId, CancellationToken cancellationToken = default);
    Task<PreAuthCountsDto> GetCountsAsync(CancellationToken cancellationToken = default);
}

public interface IClaimService
{
    Task<PagedResultDto<ClaimResponseDto>> GetClaimsAsync(int page = 1, int pageSize = 20, int? patientId = null, string? status = null, string? search = null, CancellationToken cancellationToken = default);
    Task<PagedResultDto<ClaimResponseDto>> GetMyStatementsAsync(int patientUserId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<ClaimResponseDto> GetClaimByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ClaimResponseDto> CreateClaimAsync(CreateClaimDto dto, int actorUserId, CancellationToken cancellationToken = default);
    Task<ClaimResponseDto> RecordPaymentAsync(int claimId, RecordPaymentDto dto, int actorUserId, CancellationToken cancellationToken = default);
    Task<ClaimResponseDto> DenyClaimAsync(int claimId, DenyClaimDto dto, CancellationToken cancellationToken = default);
    Task<BillingSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}
