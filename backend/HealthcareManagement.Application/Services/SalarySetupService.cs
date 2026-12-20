using HealthcareManagement.Application.DTOs.Salary;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Application.Validators;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Services;

public class SalarySetupService : ISalarySetupService
{
    private readonly ISalarySetupRepository _salaryRepository;
    private readonly IEmployeeRepository _employeeRepository;

    public SalarySetupService(
        ISalarySetupRepository salaryRepository,
        IEmployeeRepository employeeRepository)
    {
        _salaryRepository = salaryRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<SalaryConfigurationDto> GetConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var config = await EnsureActiveConfigurationAsync(cancellationToken);
        return MapConfigurationToDto(config);
    }

    public async Task<SalaryConfigurationDto> UpdateConfigurationAsync(
        UpdateSalaryConfigurationDto dto,
        CancellationToken cancellationToken = default)
    {
        SalarySetupValidator.ValidateConfiguration(dto);

        var config = await EnsureActiveConfigurationAsync(cancellationToken);

        config.ConfigName = dto.ConfigName.Trim();
        config.BasicPercent = Math.Round(dto.BasicPercent, 2);
        config.HraPercent = Math.Round(dto.HraPercent, 2);
        config.OtStartsAfterHours = Math.Round(dto.OtStartsAfterHours, 2);
        config.OtMultiplier = Math.Round(dto.OtMultiplier, 2);
        config.NightShiftAllowance = Math.Round(dto.NightShiftAllowance, 2);

        config.PfEnabled = dto.PfEnabled;
        config.PfRatePercent = Math.Round(dto.PfRatePercent, 2);
        config.PfCapAmount = Math.Round(dto.PfCapAmount, 2);

        config.EsiEnabled = dto.EsiEnabled;
        config.EsiRatePercent = Math.Round(dto.EsiRatePercent, 2);
        config.EsiGrossLimit = Math.Round(dto.EsiGrossLimit, 2);

        config.ProfessionalTaxEnabled = dto.ProfessionalTaxEnabled;
        config.ProfessionalTaxAmount = Math.Round(dto.ProfessionalTaxAmount, 2);
        config.ProfessionalTaxMinEarnings = Math.Round(dto.ProfessionalTaxMinEarnings, 2);

        config.TdsEnabled = dto.TdsEnabled;
        config.TdsStandardDeduction = Math.Round(dto.TdsStandardDeduction, 2);
        config.TdsCessPercent = Math.Round(dto.TdsCessPercent, 2);

        await _salaryRepository.UpdateConfigurationAsync(config, cancellationToken);
        return MapConfigurationToDto(config);
    }

    public async Task<List<SalaryComponentDto>> GetComponentsAsync(
        string? search = null,
        string? componentType = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        SalaryComponentType? parsedType = null;
        if (!string.IsNullOrWhiteSpace(componentType))
        {
            if (!Enum.TryParse<SalaryComponentType>(componentType.Trim(), ignoreCase: true, out var ctEnum) ||
                !Enum.IsDefined(typeof(SalaryComponentType), ctEnum))
            {
                throw new ValidationException("Invalid component type filter. Allowed: Earning, Deduction.");
            }
            parsedType = ctEnum;
        }

        var config = await EnsureActiveConfigurationAsync(cancellationToken);
        var components = await _salaryRepository.GetComponentsByConfigurationIdAsync(config.Id, cancellationToken);

        IEnumerable<SalaryComponent> filtered = components;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(c => c.Name.ToLowerInvariant().Contains(term));
        }

        if (parsedType.HasValue)
        {
            filtered = filtered.Where(c => c.ComponentType == parsedType.Value);
        }

        if (isActive.HasValue)
        {
            filtered = filtered.Where(c => c.IsActive == isActive.Value);
        }

        return filtered
            .OrderBy(c => c.ComponentType)
            .ThenBy(c => c.Name)
            .Select(MapComponentToDto)
            .ToList();
    }

    public async Task<SalaryComponentDto> GetComponentByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var component = await _salaryRepository.GetComponentByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Salary component with ID {id} was not found.");

        return MapComponentToDto(component);
    }

    public async Task<SalaryComponentDto> CreateComponentAsync(
        CreateSalaryComponentDto dto,
        CancellationToken cancellationToken = default)
    {
        SalarySetupValidator.ValidateComponent(dto.Name, dto.ComponentType, dto.CalculationMode, dto.Value);

        var config = await EnsureActiveConfigurationAsync(cancellationToken);
        var normalizedName = dto.Name.Trim();

        if (await _salaryRepository.ComponentNameExistsAsync(config.Id, normalizedName, null, cancellationToken))
        {
            throw new ConflictException($"A salary component named '{normalizedName}' already exists.");
        }

        var component = new SalaryComponent
        {
            SalaryConfigurationId = config.Id,
            Name = normalizedName,
            ComponentType = dto.ComponentType,
            CalculationMode = dto.CalculationMode,
            Value = Math.Round(dto.Value, 2),
            IsActive = dto.IsActive
        };

        await _salaryRepository.AddComponentAsync(component, cancellationToken);
        return MapComponentToDto(component);
    }

    public async Task<SalaryComponentDto> UpdateComponentAsync(
        int id,
        UpdateSalaryComponentDto dto,
        CancellationToken cancellationToken = default)
    {
        SalarySetupValidator.ValidateComponent(dto.Name, dto.ComponentType, dto.CalculationMode, dto.Value);

        var component = await _salaryRepository.GetComponentByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Salary component with ID {id} was not found.");

        var normalizedName = dto.Name.Trim();

        if (await _salaryRepository.ComponentNameExistsAsync(
            component.SalaryConfigurationId,
            normalizedName,
            component.Id,
            cancellationToken))
        {
            throw new ConflictException($"A salary component named '{normalizedName}' already exists.");
        }

        component.Name = normalizedName;
        component.ComponentType = dto.ComponentType;
        component.CalculationMode = dto.CalculationMode;
        component.Value = Math.Round(dto.Value, 2);
        component.IsActive = dto.IsActive;

        await _salaryRepository.UpdateComponentAsync(component, cancellationToken);
        return MapComponentToDto(component);
    }

    public async Task<SalaryComponentDto> UpdateComponentStatusAsync(
        int id,
        UpdateSalaryComponentStatusDto dto,
        CancellationToken cancellationToken = default)
    {
        var component = await _salaryRepository.GetComponentByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Salary component with ID {id} was not found.");

        component.IsActive = dto.IsActive;
        await _salaryRepository.UpdateComponentAsync(component, cancellationToken);

        return MapComponentToDto(component);
    }

    public async Task<List<EmployeeSalaryDto>> GetEmployeeSalariesAsync(
        string? search = null,
        int? departmentId = null,
        CancellationToken cancellationToken = default)
    {
        var config = await EnsureActiveConfigurationAsync(cancellationToken);
        var employees = await _salaryRepository.GetEmployeesForSalaryAsync(cancellationToken);

        IEnumerable<Employee> filtered = employees;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(e =>
                e.EmployeeCode.ToLowerInvariant().Contains(term) ||
                e.FirstName.ToLowerInvariant().Contains(term) ||
                e.LastName.ToLowerInvariant().Contains(term) ||
                ($"{e.FirstName} {e.LastName}").ToLowerInvariant().Contains(term));
        }

        if (departmentId.HasValue)
        {
            filtered = filtered.Where(e => e.DepartmentId == departmentId.Value);
        }

        return filtered
            .OrderBy(e => e.EmployeeCode)
            .Select(e => MapEmployeeSalaryToDto(e, config))
            .ToList();
    }

    public async Task<EmployeeSalaryDto> UpdateEmployeeSalaryAsync(
        int employeeId,
        UpdateEmployeeSalaryDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.MonthlyGrossSalary <= 0)
        {
            throw new ValidationException("Employee salary validation failed.", new Dictionary<string, string[]>
            {
                ["MonthlyGrossSalary"] = ["Monthly gross salary must be greater than zero."]
            });
        }

        var employee = await _employeeRepository.GetByIdWithDepartmentAsync(employeeId, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {employeeId} was not found.");

        employee.MonthlyGrossSalary = Math.Round(dto.MonthlyGrossSalary, 2);
        await _employeeRepository.UpdateAsync(employee, cancellationToken);

        var config = await EnsureActiveConfigurationAsync(cancellationToken);
        return MapEmployeeSalaryToDto(employee, config);
    }

    private async Task<SalaryConfiguration> EnsureActiveConfigurationAsync(CancellationToken cancellationToken)
    {
        var existing = await _salaryRepository.GetActiveConfigurationAsync(cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var defaultConfig = new SalaryConfiguration();
        return await _salaryRepository.CreateConfigurationAsync(defaultConfig, cancellationToken);
    }

    private static SalaryConfigurationDto MapConfigurationToDto(SalaryConfiguration config)
    {
        var specialAllowancePercent = Math.Round(100m - config.BasicPercent - config.HraPercent, 2);

        return new SalaryConfigurationDto
        {
            Id = config.Id,
            ConfigName = config.ConfigName,
            IsActive = config.IsActive,
            BasicPercent = config.BasicPercent,
            HraPercent = config.HraPercent,
            SpecialAllowancePercent = specialAllowancePercent,
            OtStartsAfterHours = config.OtStartsAfterHours,
            OtMultiplier = config.OtMultiplier,
            NightShiftAllowance = config.NightShiftAllowance,
            PfEnabled = config.PfEnabled,
            PfRatePercent = config.PfRatePercent,
            PfCapAmount = config.PfCapAmount,
            EsiEnabled = config.EsiEnabled,
            EsiRatePercent = config.EsiRatePercent,
            EsiGrossLimit = config.EsiGrossLimit,
            ProfessionalTaxEnabled = config.ProfessionalTaxEnabled,
            ProfessionalTaxAmount = config.ProfessionalTaxAmount,
            ProfessionalTaxMinEarnings = config.ProfessionalTaxMinEarnings,
            TdsEnabled = config.TdsEnabled,
            TdsStandardDeduction = config.TdsStandardDeduction,
            TdsCessPercent = config.TdsCessPercent,
            UpdatedAt = config.UpdatedAt
        };
    }

    private static SalaryComponentDto MapComponentToDto(SalaryComponent component) => new()
    {
        Id = component.Id,
        SalaryConfigurationId = component.SalaryConfigurationId,
        Name = component.Name,
        ComponentType = component.ComponentType.ToString(),
        CalculationMode = component.CalculationMode.ToString(),
        Value = component.Value,
        IsActive = component.IsActive,
        CreatedAt = component.CreatedAt,
        UpdatedAt = component.UpdatedAt
    };

    private static EmployeeSalaryDto MapEmployeeSalaryToDto(Employee emp, SalaryConfiguration config)
    {
        var basic = Math.Round(emp.MonthlyGrossSalary * config.BasicPercent / 100m, 2);
        var hra = Math.Round(emp.MonthlyGrossSalary * config.HraPercent / 100m, 2);
        var special = Math.Round(emp.MonthlyGrossSalary - basic - hra, 2);

        return new EmployeeSalaryDto
        {
            EmployeeId = emp.Id,
            EmployeeCode = emp.EmployeeCode,
            EmployeeName = $"{emp.FirstName} {emp.LastName}".Trim(),
            DepartmentId = emp.DepartmentId,
            DepartmentName = emp.Department?.Name ?? string.Empty,
            Designation = emp.Designation,
            Shift = emp.Shift.ToString(),
            EmploymentStatus = emp.EmploymentStatus.ToString(),
            MonthlyGrossSalary = emp.MonthlyGrossSalary,
            BasicAmount = basic,
            HraAmount = hra,
            SpecialAllowanceAmount = special,
            UpdatedAt = emp.UpdatedAt
        };
    }
}
