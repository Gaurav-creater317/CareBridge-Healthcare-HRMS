using CareBridge.PatientService.Application.DTOs;
using CareBridge.PatientService.Domain.Entities;
using CareBridge.PatientService.Domain.Enums;
using CareBridge.Shared.Models;

namespace CareBridge.PatientService.Application.Interfaces;

public interface IPatientRepository
{
    Task<Patient?> GetByIdAsync(int id, bool includeInsurance = false, CancellationToken cancellationToken = default);
    Task<Patient?> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<Patient?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<Patient?> FindDuplicateAsync(
        string email,
        string firstName,
        string lastName,
        DateOnly dateOfBirth,
        string phoneNumber,
        int? excludePatientId = null,
        CancellationToken cancellationToken = default);
    Task<string> GenerateNextPatientCodeAsync(CancellationToken cancellationToken = default);
    Task<(List<Patient> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        PatientStatus? status,
        string? sortBy,
        string? sortDir,
        CancellationToken cancellationToken = default);
    Task<List<Patient>> SearchAsync(string query, int maxResults = 25, CancellationToken cancellationToken = default);
    Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);
    Task<int> GetCountByStatusAsync(PatientStatus status, CancellationToken cancellationToken = default);
    Task<int> GetCountRegisteredOnDateAsync(DateOnly utcDate, CancellationToken cancellationToken = default);
    Task<List<Patient>> GetRecentPatientsAsync(int count, CancellationToken cancellationToken = default);
    Task<Dictionary<DateOnly, int>> GetDailyRegistrationCountsAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default);
    Task AddAsync(Patient patient, CancellationToken cancellationToken = default);
    Task UpdateAsync(Patient patient, CancellationToken cancellationToken = default);
    Task<InsuranceDetail> FindOrCreateInsuranceAsync(
        int patientId,
        string provider,
        string policyNumber,
        string policyHolderName,
        CancellationToken cancellationToken = default);
    Task<InsuranceDetail?> GetInsuranceByIdAsync(int insuranceId, CancellationToken cancellationToken = default);
}

public interface IIdentityInternalClient
{
    Task<IdentityUserDto?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<IdentityUserDto?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default);
}

public interface IBillingInternalClient
{
    Task<(int PendingCount, int TotalCount)> GetPreAuthorizationCountsAsync(CancellationToken cancellationToken = default);
}

public sealed record IdentityUserDto(int Id, string FullName, string Username, string Role, bool IsActive);

public interface IPatientService
{
    Task<PatientResponseDto> CreatePatientAsync(CreatePatientDto dto, CancellationToken cancellationToken = default);
    Task<PagedResultDto<PatientResponseDto>> GetPatientsAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        string? status = null,
        string? sortBy = "createdAt",
        string? sortDir = "desc",
        CancellationToken cancellationToken = default);
    Task<List<PatientResponseDto>> SearchPatientsAsync(string query, CancellationToken cancellationToken = default);
    Task<PatientResponseDto> GetPatientByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PatientSummaryDto> GetPatientSummaryAsync(int id, CancellationToken cancellationToken = default);
    Task<PatientResponseDto> GetMyPatientProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<PatientResponseDto> UpdateMyPatientProfileAsync(int userId, UpdateMyPatientProfileDto dto, CancellationToken cancellationToken = default);
    Task<PatientResponseDto> UpdatePatientAsync(int id, UpdatePatientDto dto, CancellationToken cancellationToken = default);
    Task<PatientResponseDto> UpdatePatientStatusAsync(int id, UpdatePatientStatusDto dto, CancellationToken cancellationToken = default);
    Task<PatientResponseDto> LinkUserAsync(int id, int? userId, CancellationToken cancellationToken = default);
    Task<FrontDeskDashboardDto> GetFrontDeskDashboardAsync(CancellationToken cancellationToken = default);
    Task<InternalPatientDto> GetInternalPatientAsync(int id, CancellationToken cancellationToken = default);
    Task<InternalPatientDto> GetInternalPatientByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<InternalInsuranceDto> EnsureInsuranceAsync(int patientId, EnsureInsuranceRequestDto request, CancellationToken cancellationToken = default);
    Task<InternalInsuranceDto?> GetInsuranceByIdAsync(int insuranceId, CancellationToken cancellationToken = default);
    Task<PatientMetricsDto> GetMetricsAsync(CancellationToken cancellationToken = default);
}

public interface IAiDocumentExtractorService
{
    Task<AiExtractResponseDto> ExtractPatientInfoAsync(UploadedFileDto document, CancellationToken cancellationToken = default);
}
