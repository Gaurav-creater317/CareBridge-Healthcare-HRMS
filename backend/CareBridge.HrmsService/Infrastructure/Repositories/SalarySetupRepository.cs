using Dapper;
using CareBridge.HrmsService.Application.Interfaces;
using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Infrastructure.Data;

namespace CareBridge.HrmsService.Infrastructure.Repositories;

public class SalarySetupRepository : ISalarySetupRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public SalarySetupRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<SalaryConfiguration?> GetActiveConfigurationAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT TOP 1
    Id, ConfigName, IsActive, BasicPercent, HraPercent,
    OtStartsAfterHours, OtMultiplier, NightShiftAllowance,
    PfEnabled, PfRatePercent, PfCapAmount,
    EsiEnabled, EsiRatePercent, EsiGrossLimit,
    ProfessionalTaxEnabled, ProfessionalTaxAmount, ProfessionalTaxMinEarnings,
    TdsEnabled, TdsStandardDeduction, TdsCessPercent,
    CreatedAt, UpdatedAt
FROM dbo.SalaryConfigurations
ORDER BY CASE WHEN IsActive = 1 THEN 0 ELSE 1 END, Id ASC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.QueryFirstOrDefaultAsync<SalaryConfiguration>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));
    }

    public async Task<SalaryConfiguration> CreateConfigurationAsync(
        SalaryConfiguration config,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        config.CreatedAt = now;
        config.UpdatedAt = now;

        const string sql = @"
INSERT INTO dbo.SalaryConfigurations (
    ConfigName, IsActive, BasicPercent, HraPercent,
    OtStartsAfterHours, OtMultiplier, NightShiftAllowance,
    PfEnabled, PfRatePercent, PfCapAmount,
    EsiEnabled, EsiRatePercent, EsiGrossLimit,
    ProfessionalTaxEnabled, ProfessionalTaxAmount, ProfessionalTaxMinEarnings,
    TdsEnabled, TdsStandardDeduction, TdsCessPercent,
    CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (
    @ConfigName, @IsActive, @BasicPercent, @HraPercent,
    @OtStartsAfterHours, @OtMultiplier, @NightShiftAllowance,
    @PfEnabled, @PfRatePercent, @PfCapAmount,
    @EsiEnabled, @EsiRatePercent, @EsiGrossLimit,
    @ProfessionalTaxEnabled, @ProfessionalTaxAmount, @ProfessionalTaxMinEarnings,
    @TdsEnabled, @TdsStandardDeduction, @TdsCessPercent,
    @CreatedAt, @UpdatedAt);";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        config.Id = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, config, cancellationToken: cancellationToken));

        return config;
    }

    public async Task UpdateConfigurationAsync(
        SalaryConfiguration config,
        CancellationToken cancellationToken = default)
    {
        config.UpdatedAt = DateTime.UtcNow;

        const string sql = @"
UPDATE dbo.SalaryConfigurations
SET
    ConfigName = @ConfigName,
    IsActive = @IsActive,
    BasicPercent = @BasicPercent,
    HraPercent = @HraPercent,
    OtStartsAfterHours = @OtStartsAfterHours,
    OtMultiplier = @OtMultiplier,
    NightShiftAllowance = @NightShiftAllowance,
    PfEnabled = @PfEnabled,
    PfRatePercent = @PfRatePercent,
    PfCapAmount = @PfCapAmount,
    EsiEnabled = @EsiEnabled,
    EsiRatePercent = @EsiRatePercent,
    EsiGrossLimit = @EsiGrossLimit,
    ProfessionalTaxEnabled = @ProfessionalTaxEnabled,
    ProfessionalTaxAmount = @ProfessionalTaxAmount,
    ProfessionalTaxMinEarnings = @ProfessionalTaxMinEarnings,
    TdsEnabled = @TdsEnabled,
    TdsStandardDeduction = @TdsStandardDeduction,
    TdsCessPercent = @TdsCessPercent,
    UpdatedAt = @UpdatedAt
WHERE Id = @Id;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(
            new CommandDefinition(sql, config, cancellationToken: cancellationToken));
    }

    public async Task<List<SalaryComponent>> GetComponentsByConfigurationIdAsync(
        int salaryConfigurationId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    Id, SalaryConfigurationId, Name, ComponentType, CalculationMode,
    Value, IsActive, CreatedAt, UpdatedAt
FROM dbo.SalaryComponents
WHERE SalaryConfigurationId = @SalaryConfigurationId
ORDER BY ComponentType ASC, Name ASC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<SalaryComponent>(
            new CommandDefinition(
                sql,
                new { SalaryConfigurationId = salaryConfigurationId },
                cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<SalaryComponent?> GetComponentByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    Id, SalaryConfigurationId, Name, ComponentType, CalculationMode,
    Value, IsActive, CreatedAt, UpdatedAt
FROM dbo.SalaryComponents
WHERE Id = @Id;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.QueryFirstOrDefaultAsync<SalaryComponent>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<bool> ComponentNameExistsAsync(
        int salaryConfigurationId,
        string name,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT CASE WHEN EXISTS (
    SELECT 1
    FROM dbo.SalaryComponents
    WHERE SalaryConfigurationId = @SalaryConfigurationId
      AND LOWER(Name) = @NormalizedName
      AND (@ExcludeId IS NULL OR Id <> @ExcludeId)
) THEN 1 ELSE 0 END;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                sql,
                new
                {
                    SalaryConfigurationId = salaryConfigurationId,
                    NormalizedName = name.Trim().ToLowerInvariant(),
                    ExcludeId = excludeId
                },
                cancellationToken: cancellationToken));
    }

    public async Task AddComponentAsync(SalaryComponent component, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        component.CreatedAt = now;
        component.UpdatedAt = now;

        const string sql = @"
INSERT INTO dbo.SalaryComponents (
    SalaryConfigurationId, Name, ComponentType, CalculationMode,
    Value, IsActive, CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (
    @SalaryConfigurationId, @Name, @ComponentType, @CalculationMode,
    @Value, @IsActive, @CreatedAt, @UpdatedAt);";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        component.Id = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new
                {
                    component.SalaryConfigurationId,
                    component.Name,
                    ComponentType = component.ComponentType.ToString(),
                    CalculationMode = component.CalculationMode.ToString(),
                    component.Value,
                    component.IsActive,
                    component.CreatedAt,
                    component.UpdatedAt
                },
                cancellationToken: cancellationToken));
    }

    public async Task UpdateComponentAsync(SalaryComponent component, CancellationToken cancellationToken = default)
    {
        component.UpdatedAt = DateTime.UtcNow;

        const string sql = @"
UPDATE dbo.SalaryComponents
SET
    Name = @Name,
    ComponentType = @ComponentType,
    CalculationMode = @CalculationMode,
    Value = @Value,
    IsActive = @IsActive,
    UpdatedAt = @UpdatedAt
WHERE Id = @Id;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    component.Id,
                    component.Name,
                    ComponentType = component.ComponentType.ToString(),
                    CalculationMode = component.CalculationMode.ToString(),
                    component.Value,
                    component.IsActive,
                    component.UpdatedAt
                },
                cancellationToken: cancellationToken));
    }

    public async Task<List<Employee>> GetEmployeesForSalaryAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.Employees e
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
ORDER BY e.EmployeeCode ASC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<Employee, Department, Employee>(
            new CommandDefinition(sql, cancellationToken: cancellationToken),
            (employee, department) =>
            {
                employee.Department = department;
                return employee;
            },
            splitOn: "Id");

        return rows.ToList();
    }
}
