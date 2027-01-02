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

        await SyncStaffEmployeesAsync(connection, transaction, now, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task SyncStaffEmployeesAsync(
        System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction,
        DateTime now,
        CancellationToken cancellationToken)
    {
        const string linkExistingSql = @"
DECLARE @UserId INT;
SELECT TOP 1 @UserId = Id FROM dbo.Users WHERE Username = @Username;
IF @UserId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.Employees WHERE UserId = @UserId)
BEGIN
    UPDATE dbo.Employees
    SET UserId = @UserId, UpdatedAt = @UpdatedAt
    WHERE EmployeeCode = @EmployeeCode AND UserId IS NULL;
END";

        var existingLinks = new (string EmployeeCode, string Username)[]
        {
            ("9999", "gaurav.mehra"),
            ("E991", "rahul.verma")
        };

        foreach (var (code, username) in existingLinks)
        {
            await connection.ExecuteAsync(
                new CommandDefinition(
                    linkExistingSql,
                    new { EmployeeCode = code, Username = username, UpdatedAt = now },
                    transaction: transaction,
                    cancellationToken: cancellationToken));
        }

        const string ensureEmployeeSql = @"
DECLARE @DeptId INT;
DECLARE @UserId INT;
SELECT TOP 1 @DeptId = Id FROM dbo.Departments WHERE Name = @DepartmentName;
SELECT TOP 1 @UserId = Id FROM dbo.Users WHERE Username = @Username;

IF @DeptId IS NOT NULL
   AND NOT EXISTS (
       SELECT 1 FROM dbo.Employees
       WHERE EmployeeCode = @EmployeeCode
          OR (@Email IS NOT NULL AND LOWER(Email) = LOWER(@Email))
          OR (@UserId IS NOT NULL AND UserId = @UserId)
   )
BEGIN
    INSERT INTO dbo.Employees (
        EmployeeCode, FirstName, LastName, Email, Phone,
        Designation, DepartmentId, Shift, MonthlyGrossSalary,
        DateOfJoining, EmploymentStatus, UserId, CreatedAt, UpdatedAt)
    VALUES (
        @EmployeeCode, @FirstName, @LastName, @Email, @Phone,
        @Designation, @DeptId, @Shift, @MonthlyGrossSalary,
        @DateOfJoining, @EmploymentStatus, @UserId, @CreatedAt, @UpdatedAt);
END";

        var staffSeed = new[]
        {
            new
            {
                EmployeeCode = "EMP-1001",
                FirstName = "Anita",
                LastName = "Sharma",
                Email = "admin@healthcare.local",
                Phone = "9000001001",
                Designation = "Hospital Administrator",
                DepartmentName = "Admin",
                Shift = "Day",
                MonthlyGrossSalary = 95000.00m,
                DateOfJoining = new DateOnly(2026, 1, 15),
                EmploymentStatus = "Active",
                Username = "admin"
            },
            new
            {
                EmployeeCode = "EMP-1002",
                FirstName = "Sarah",
                LastName = "Jenkins",
                Email = "frontdesk@healthcare.local",
                Phone = "9000001002",
                Designation = "Front Desk Coordinator",
                DepartmentName = "Admin",
                Shift = "Day",
                MonthlyGrossSalary = 45000.00m,
                DateOfJoining = new DateOnly(2026, 2, 1),
                EmploymentStatus = "Active",
                Username = "frontdesk"
            },
            new
            {
                EmployeeCode = "EMP-1003",
                FirstName = "Jordan",
                LastName = "Wilson",
                Email = "doctor@healthcare.local",
                Phone = "9000001003",
                Designation = "Attending Physician",
                DepartmentName = "Medical",
                Shift = "Day",
                MonthlyGrossSalary = 110000.00m,
                DateOfJoining = new DateOnly(2026, 1, 20),
                EmploymentStatus = "Active",
                Username = "doctor"
            },
            new
            {
                EmployeeCode = "EMP-1004",
                FirstName = "Alex",
                LastName = "Morgan",
                Email = "nurse@healthcare.local",
                Phone = "9000001004",
                Designation = "Registered Nurse",
                DepartmentName = "Nursing",
                Shift = "Day",
                MonthlyGrossSalary = 58000.00m,
                DateOfJoining = new DateOnly(2026, 2, 10),
                EmploymentStatus = "Active",
                Username = "nurse"
            },
            new
            {
                EmployeeCode = "EMP-1005",
                FirstName = "Casey",
                LastName = "Brooks",
                Email = "billing@healthcare.local",
                Phone = "9000001005",
                Designation = "Billing Specialist",
                DepartmentName = "Admin",
                Shift = "Day",
                MonthlyGrossSalary = 52000.00m,
                DateOfJoining = new DateOnly(2026, 2, 15),
                EmploymentStatus = "Active",
                Username = "billing"
            }
        };

        foreach (var item in staffSeed)
        {
            await connection.ExecuteAsync(
                new CommandDefinition(
                    ensureEmployeeSql,
                    new
                    {
                        item.EmployeeCode,
                        item.FirstName,
                        item.LastName,
                        item.Email,
                        item.Phone,
                        item.Designation,
                        item.DepartmentName,
                        item.Shift,
                        item.MonthlyGrossSalary,
                        item.DateOfJoining,
                        item.EmploymentStatus,
                        item.Username,
                        CreatedAt = now,
                        UpdatedAt = now
                    },
                    transaction: transaction,
                    cancellationToken: cancellationToken));
        }
    }
}
