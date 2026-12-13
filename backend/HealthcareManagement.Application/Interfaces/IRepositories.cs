using HealthcareManagement.Domain.Entities;

namespace HealthcareManagement.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken cancellationToken = default);
    Task<User?> GetByIdWithRoleAsync(int id, CancellationToken cancellationToken = default);
}

public interface IPatientRepository
{
    Task<Patient?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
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
        string? sortBy,
        string? sortDir,
        CancellationToken cancellationToken = default);
    Task<List<Patient>> SearchAsync(string query, int maxResults = 25, CancellationToken cancellationToken = default);
    Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);
    Task<int> GetCountRegisteredOnDateAsync(DateOnly utcDate, CancellationToken cancellationToken = default);
    Task<List<Patient>> GetRecentPatientsAsync(int count, CancellationToken cancellationToken = default);
    Task<Dictionary<DateOnly, int>> GetDailyRegistrationCountsAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default);
    Task AddAsync(Patient patient, CancellationToken cancellationToken = default);
    Task UpdateAsync(Patient patient, CancellationToken cancellationToken = default);
}

public interface IPreAuthorizationRepository
{
    Task<PreAuthorization?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<PreAuthorizationDocument?> GetDocumentAsync(int preAuthorizationId, int documentId, CancellationToken cancellationToken = default);
    Task<(List<PreAuthorization> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        int? patientId,
        CancellationToken cancellationToken = default);
    Task<string> GenerateNextRequestNumberAsync(CancellationToken cancellationToken = default);
    Task<InsuranceDetail?> FindInsuranceAsync(int patientId, string policyNumber, CancellationToken cancellationToken = default);
    Task AddInsuranceAsync(InsuranceDetail insuranceDetail, CancellationToken cancellationToken = default);
    Task AddAsync(PreAuthorization preAuthorization, CancellationToken cancellationToken = default);
    Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);
    Task<int> GetPendingCountAsync(CancellationToken cancellationToken = default);
}
