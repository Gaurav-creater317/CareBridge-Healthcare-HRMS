using CareBridge.HrmsService.Domain.Entities;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface ISalarySetupRepository
{
    Task<SalaryConfiguration?> GetActiveConfigurationAsync(CancellationToken cancellationToken = default);
    Task<SalaryConfiguration> CreateConfigurationAsync(SalaryConfiguration config, CancellationToken cancellationToken = default);
    Task UpdateConfigurationAsync(SalaryConfiguration config, CancellationToken cancellationToken = default);
    Task<List<SalaryComponent>> GetComponentsByConfigurationIdAsync(int salaryConfigurationId, CancellationToken cancellationToken = default);
    Task<SalaryComponent?> GetComponentByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ComponentNameExistsAsync(
        int salaryConfigurationId,
        string name,
        int? excludeId = null,
        CancellationToken cancellationToken = default);
    Task AddComponentAsync(SalaryComponent component, CancellationToken cancellationToken = default);
    Task UpdateComponentAsync(SalaryComponent component, CancellationToken cancellationToken = default);
    Task<List<Employee>> GetEmployeesForSalaryAsync(CancellationToken cancellationToken = default);
}
