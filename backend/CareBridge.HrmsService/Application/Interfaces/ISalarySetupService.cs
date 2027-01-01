using CareBridge.HrmsService.Application.DTOs.Salary;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface ISalarySetupService
{
    Task<SalaryConfigurationDto> GetConfigurationAsync(CancellationToken cancellationToken = default);
    Task<SalaryConfigurationDto> UpdateConfigurationAsync(UpdateSalaryConfigurationDto dto, CancellationToken cancellationToken = default);

    Task<List<SalaryComponentDto>> GetComponentsAsync(
        string? search = null,
        string? componentType = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);
    Task<SalaryComponentDto> GetComponentByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<SalaryComponentDto> CreateComponentAsync(CreateSalaryComponentDto dto, CancellationToken cancellationToken = default);
    Task<SalaryComponentDto> UpdateComponentAsync(int id, UpdateSalaryComponentDto dto, CancellationToken cancellationToken = default);
    Task<SalaryComponentDto> UpdateComponentStatusAsync(int id, UpdateSalaryComponentStatusDto dto, CancellationToken cancellationToken = default);

    Task<List<EmployeeSalaryDto>> GetEmployeeSalariesAsync(
        string? search = null,
        int? departmentId = null,
        CancellationToken cancellationToken = default);
    Task<EmployeeSalaryDto> UpdateEmployeeSalaryAsync(
        int employeeId,
        UpdateEmployeeSalaryDto dto,
        CancellationToken cancellationToken = default);
}
