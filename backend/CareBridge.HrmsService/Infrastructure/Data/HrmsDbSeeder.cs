using Dapper;
using CareBridge.HrmsService.Domain.Entities;

namespace CareBridge.HrmsService.Infrastructure.Data;

public static class HrmsDbSeeder
{
    public static async Task SeedAsync(
        IDbConnectionFactory connectionFactory,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var now = DateTime.UtcNow;

        var existingDepartmentCount = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                "SELECT COUNT(1) FROM dbo.Departments;",
                transaction: transaction,
                cancellationToken: cancellationToken));

        if (existingDepartmentCount == 0)
        {
            var defaultDepartments = new List<Department>
            {
                new() { Name = "Medical", Description = "Doctors, consultants, and clinical residents", IsActive = true },
                new() { Name = "Nursing", Description = "Nursing supervisors and staff nurses", IsActive = true },
                new() { Name = "Pharmacy", Description = "Hospital pharmacy and dispensing staff", IsActive = true },
                new() { Name = "Laboratory", Description = "Pathology and diagnostic lab technicians", IsActive = true },
                new() { Name = "Radiology", Description = "Imaging and radiography specialists", IsActive = true },
                new() { Name = "Admin", Description = "HR, finance, and hospital administration", IsActive = true },
                new() { Name = "Support", Description = "Ward attendants and facility support staff", IsActive = true }
            };

            const string insertDepartmentSql = @"
IF NOT EXISTS (SELECT 1 FROM dbo.Departments WHERE Name = @Name)
BEGIN
    INSERT INTO dbo.Departments (Name, Description, IsActive, CreatedAt, UpdatedAt)
    VALUES (@Name, @Description, @IsActive, @CreatedAt, @UpdatedAt);
END";

            foreach (var department in defaultDepartments)
            {
                await connection.ExecuteAsync(
                    new CommandDefinition(
                        insertDepartmentSql,
                        new
                        {
                            department.Name,
                            department.Description,
                            department.IsActive,
                            CreatedAt = now,
                            UpdatedAt = now
                        },
                        transaction: transaction,
                        cancellationToken: cancellationToken));
            }
        }

        var existingSalaryConfigCount = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                "SELECT COUNT(1) FROM dbo.SalaryConfigurations;",
                transaction: transaction,
                cancellationToken: cancellationToken));

        if (existingSalaryConfigCount == 0)
        {
            var defaultConfig = new SalaryConfiguration();

            const string insertConfigSql = @"
INSERT INTO dbo.SalaryConfigurations (
    ConfigName, IsActive, BasicPercent, HraPercent,
    OtStartsAfterHours, OtMultiplier, NightShiftAllowance,
    PfEnabled, PfRatePercent, PfCapAmount,
    EsiEnabled, EsiRatePercent, EsiGrossLimit,
    ProfessionalTaxEnabled, ProfessionalTaxAmount, ProfessionalTaxMinEarnings,
    TdsEnabled, TdsStandardDeduction, TdsCessPercent,
    CreatedAt, UpdatedAt)
VALUES (
    @ConfigName, @IsActive, @BasicPercent, @HraPercent,
    @OtStartsAfterHours, @OtMultiplier, @NightShiftAllowance,
    @PfEnabled, @PfRatePercent, @PfCapAmount,
    @EsiEnabled, @EsiRatePercent, @EsiGrossLimit,
    @ProfessionalTaxEnabled, @ProfessionalTaxAmount, @ProfessionalTaxMinEarnings,
    @TdsEnabled, @TdsStandardDeduction, @TdsCessPercent,
    @CreatedAt, @UpdatedAt);";

            await connection.ExecuteAsync(
                new CommandDefinition(
                    insertConfigSql,
                    new
                    {
                        defaultConfig.ConfigName,
                        defaultConfig.IsActive,
                        defaultConfig.BasicPercent,
                        defaultConfig.HraPercent,
                        defaultConfig.OtStartsAfterHours,
                        defaultConfig.OtMultiplier,
                        defaultConfig.NightShiftAllowance,
                        defaultConfig.PfEnabled,
                        defaultConfig.PfRatePercent,
                        defaultConfig.PfCapAmount,
                        defaultConfig.EsiEnabled,
                        defaultConfig.EsiRatePercent,
                        defaultConfig.EsiGrossLimit,
                        defaultConfig.ProfessionalTaxEnabled,
                        defaultConfig.ProfessionalTaxAmount,
                        defaultConfig.ProfessionalTaxMinEarnings,
                        defaultConfig.TdsEnabled,
                        defaultConfig.TdsStandardDeduction,
                        defaultConfig.TdsCessPercent,
                        CreatedAt = now,
                        UpdatedAt = now
                    },
                    transaction: transaction,
                    cancellationToken: cancellationToken));
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
