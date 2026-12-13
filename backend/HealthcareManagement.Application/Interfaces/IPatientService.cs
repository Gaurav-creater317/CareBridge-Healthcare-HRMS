using HealthcareManagement.Application.DTOs.Patient;

namespace HealthcareManagement.Application.Interfaces;

public interface IPatientService
{
    Task<PatientResponseDto> CreatePatientAsync(CreatePatientDto dto, CancellationToken cancellationToken = default);
    Task<PagedResultDto<PatientResponseDto>> GetPatientsAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        string? sortBy = "createdAt",
        string? sortDir = "desc",
        CancellationToken cancellationToken = default);
    Task<List<PatientResponseDto>> SearchPatientsAsync(string query, CancellationToken cancellationToken = default);
    Task<PatientResponseDto> GetPatientByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PatientResponseDto> UpdatePatientAsync(int id, UpdatePatientDto dto, CancellationToken cancellationToken = default);
}
