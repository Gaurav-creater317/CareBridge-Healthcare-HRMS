using HealthcareManagement.Application.DTOs.Employee;
using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Interfaces;

public interface IEmployeeService
{
    Task<PagedResultDto<EmployeeResponseDto>> GetEmployeesAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        int? departmentId = null,
        EmploymentStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<EmployeeResponseDto> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<EmployeeResponseDto> CreateEmployeeAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default);
    Task<EmployeeResponseDto> UpdateEmployeeAsync(int id, UpdateEmployeeDto dto, CancellationToken cancellationToken = default);
    Task<EmployeeResponseDto> UpdateEmployeeStatusAsync(int id, UpdateEmployeeStatusDto dto, CancellationToken cancellationToken = default);
    Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
}
