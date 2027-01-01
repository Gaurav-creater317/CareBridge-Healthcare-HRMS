using Dapper;
using CareBridge.HrmsService.Application.Interfaces;
using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Domain.Enums;
using CareBridge.HrmsService.Infrastructure.Data;
using Microsoft.Data.SqlClient;

namespace CareBridge.HrmsService.Infrastructure.Repositories;

public class PayrollRepository : IPayrollRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public PayrollRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<PayrollRun>> GetAllRunsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    r.Id, r.PayrollMonth, r.Status, r.TotalGrossEarnings, r.TotalDeductions,
    r.TotalNetPay, r.TotalLopAmount, r.LockedAt, r.ApprovedAt, r.DisbursedAt,
    r.ProcessedByUserId, r.CreatedAt, r.UpdatedAt,
    u.Id, u.FullName, u.Username, u.Email, u.RoleId, u.IsActive, u.CreatedAt, u.UpdatedAt
FROM dbo.PayrollRuns r
LEFT JOIN dbo.Users u ON r.ProcessedByUserId = u.Id
ORDER BY r.PayrollMonth DESC, r.Id DESC;

SELECT Id, PayrollRunId
FROM dbo.Payslips;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, cancellationToken: cancellationToken));

        var runs = multi.Read<PayrollRun, User?, PayrollRun>(
            (run, processedByUser) =>
            {
                run.ProcessedByUser = processedByUser is not null && processedByUser.Id > 0
                    ? processedByUser
                    : null;
                run.Payslips = new List<Payslip>();
                return run;
            },
            splitOn: "Id").ToList();

        var payslipStubs = (await multi.ReadAsync<Payslip>()).ToList();
        var runById = runs.ToDictionary(r => r.Id);

        foreach (var stub in payslipStubs)
        {
            if (runById.TryGetValue(stub.PayrollRunId, out var run))
            {
                run.Payslips.Add(stub);
            }
        }

        return runs;
    }

    public async Task<PayrollRun?> GetRunByIdWithPayslipsAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    r.Id, r.PayrollMonth, r.Status, r.TotalGrossEarnings, r.TotalDeductions,
    r.TotalNetPay, r.TotalLopAmount, r.LockedAt, r.ApprovedAt, r.DisbursedAt,
    r.ProcessedByUserId, r.CreatedAt, r.UpdatedAt,
    u.Id, u.FullName, u.Username, u.Email, u.RoleId, u.IsActive, u.CreatedAt, u.UpdatedAt
FROM dbo.PayrollRuns r
LEFT JOIN dbo.Users u ON r.ProcessedByUserId = u.Id
WHERE r.Id = @Id;

SELECT
    p.Id, p.PayrollRunId, p.EmployeeId, p.TotalDays, p.PaidDays, p.LopDays,
    p.OvertimeHours, p.NightShifts, p.BasicAmount, p.HraAmount,
    p.SpecialAllowanceAmount, p.OvertimeAmount, p.NightAllowanceAmount,
    p.CustomEarningsAmount, p.CustomEarningsJson, p.GrossEarnings,
    p.PfAmount, p.EsiAmount, p.ProfessionalTaxAmount, p.TdsAmount,
    p.CustomDeductionsAmount, p.CustomDeductionsJson, p.TotalDeductions,
    p.NetPay, p.LopAmount, p.AttentionFlag, p.CreatedAt, p.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.Payslips p
INNER JOIN dbo.Employees e ON p.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
WHERE p.PayrollRunId = @Id;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));

        var run = multi.Read<PayrollRun, User?, PayrollRun>(
            (payrollRun, processedByUser) =>
            {
                payrollRun.ProcessedByUser = processedByUser is not null && processedByUser.Id > 0
                    ? processedByUser
                    : null;
                payrollRun.Payslips = new List<Payslip>();
                return payrollRun;
            },
            splitOn: "Id").FirstOrDefault();

        if (run is null)
        {
            return null;
        }

        var payslips = multi.Read<Payslip, Employee, Department, Payslip>(
            (payslip, employee, department) =>
            {
                employee.Department = department;
                payslip.Employee = employee;
                payslip.PayrollRun = run;
                return payslip;
            },
            splitOn: "Id,Id").ToList();

        run.Payslips = payslips;
        return run;
    }

    public async Task<PayrollRun?> GetRunByMonthAsync(string payrollMonth, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT TOP 1
    Id, PayrollMonth, Status, TotalGrossEarnings, TotalDeductions,
    TotalNetPay, TotalLopAmount, LockedAt, ApprovedAt, DisbursedAt,
    ProcessedByUserId, CreatedAt, UpdatedAt
FROM dbo.PayrollRuns
WHERE PayrollMonth = @PayrollMonth;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.QueryFirstOrDefaultAsync<PayrollRun>(
            new CommandDefinition(
                sql,
                new { PayrollMonth = payrollMonth },
                cancellationToken: cancellationToken));
    }

    public async Task<List<Employee>> GetEligibleEmployeesForPeriodAsync(
        DateOnly monthEnd,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.Employees e
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
WHERE e.EmploymentStatus IN (@ActiveStatus, @OnLeaveStatus)
  AND e.DateOfJoining <= @MonthEnd
ORDER BY e.EmployeeCode ASC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<Employee, Department, Employee>(
            new CommandDefinition(
                sql,
                new
                {
                    ActiveStatus = EmploymentStatus.Active.ToString(),
                    OnLeaveStatus = EmploymentStatus.OnLeave.ToString(),
                    MonthEnd = monthEnd
                },
                cancellationToken: cancellationToken),
            (employee, department) =>
            {
                employee.Department = department;
                return employee;
            },
            splitOn: "Id");

        return rows.ToList();
    }

    public async Task<List<AttendanceRecord>> GetAttendanceForMonthAsync(
        DateOnly monthStart,
        DateOnly monthEnd,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    Id, EmployeeId, Date, Status, CheckInTime, CheckOutTime,
    WorkedHours, IsLate, IsManualOverride, Remarks, CreatedAt, UpdatedAt
FROM dbo.AttendanceRecords
WHERE Date >= @MonthStart AND Date <= @MonthEnd;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<AttendanceRecord>(
            new CommandDefinition(
                sql,
                new { MonthStart = monthStart, MonthEnd = monthEnd },
                cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<PayrollRun> CreatePayrollRunWithPayslipsAsync(
        PayrollRun payrollRun,
        List<Payslip> payslips,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var now = DateTime.UtcNow;
            payrollRun.CreatedAt = now;
            payrollRun.UpdatedAt = now;

            const string insertRunSql = @"
INSERT INTO dbo.PayrollRuns (
    PayrollMonth, Status, TotalGrossEarnings, TotalDeductions, TotalNetPay,
    TotalLopAmount, LockedAt, ApprovedAt, DisbursedAt, ProcessedByUserId,
    CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (
    @PayrollMonth, @Status, @TotalGrossEarnings, @TotalDeductions, @TotalNetPay,
    @TotalLopAmount, @LockedAt, @ApprovedAt, @DisbursedAt, @ProcessedByUserId,
    @CreatedAt, @UpdatedAt);";

            payrollRun.Id = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition(
                    insertRunSql,
                    new
                    {
                        payrollRun.PayrollMonth,
                        Status = payrollRun.Status.ToString(),
                        payrollRun.TotalGrossEarnings,
                        payrollRun.TotalDeductions,
                        payrollRun.TotalNetPay,
                        payrollRun.TotalLopAmount,
                        payrollRun.LockedAt,
                        payrollRun.ApprovedAt,
                        payrollRun.DisbursedAt,
                        payrollRun.ProcessedByUserId,
                        payrollRun.CreatedAt,
                        payrollRun.UpdatedAt
                    },
                    transaction: transaction,
                    cancellationToken: cancellationToken));

            await InsertPayslipsAsync(connection, transaction, payrollRun.Id, payslips, now, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return payrollRun;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> ReplaceDraftPayslipsAsync(
        PayrollRun updatedRun,
        List<Payslip> newPayslips,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var now = DateTime.UtcNow;

            const string updateRunSql = @"
UPDATE dbo.PayrollRuns
SET
    TotalGrossEarnings = @TotalGrossEarnings,
    TotalDeductions = @TotalDeductions,
    TotalNetPay = @TotalNetPay,
    TotalLopAmount = @TotalLopAmount,
    ProcessedByUserId = @ProcessedByUserId,
    UpdatedAt = @UpdatedAt
WHERE Id = @Id AND Status = @DraftStatus;";

            var rowsUpdated = await connection.ExecuteAsync(
                new CommandDefinition(
                    updateRunSql,
                    new
                    {
                        updatedRun.Id,
                        updatedRun.TotalGrossEarnings,
                        updatedRun.TotalDeductions,
                        updatedRun.TotalNetPay,
                        updatedRun.TotalLopAmount,
                        updatedRun.ProcessedByUserId,
                        UpdatedAt = now,
                        DraftStatus = PayrollStatus.Draft.ToString()
                    },
                    transaction: transaction,
                    cancellationToken: cancellationToken));

            if (rowsUpdated != 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            const string deletePayslipsSql = @"
DELETE FROM dbo.Payslips
WHERE PayrollRunId = @PayrollRunId;";

            await connection.ExecuteAsync(
                new CommandDefinition(
                    deletePayslipsSql,
                    new { PayrollRunId = updatedRun.Id },
                    transaction: transaction,
                    cancellationToken: cancellationToken));

            await InsertPayslipsAsync(connection, transaction, updatedRun.Id, newPayslips, now, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> TryTransitionRunStatusAsync(
        int payrollRunId,
        PayrollStatus expectedCurrentStatus,
        PayrollStatus targetStatus,
        int reviewerUserId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        const string sql = @"
UPDATE dbo.PayrollRuns
SET
    Status = @TargetStatus,
    ProcessedByUserId = @ReviewerUserId,
    LockedAt = CASE WHEN @TargetStatus = @LockedStatus THEN @Now ELSE LockedAt END,
    ApprovedAt = CASE WHEN @TargetStatus = @ApprovedStatus THEN @Now ELSE ApprovedAt END,
    DisbursedAt = CASE WHEN @TargetStatus = @DisbursedStatus THEN @Now ELSE DisbursedAt END,
    UpdatedAt = @Now
WHERE Id = @Id AND Status = @ExpectedStatus;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rowsUpdated = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    Id = payrollRunId,
                    ExpectedStatus = expectedCurrentStatus.ToString(),
                    TargetStatus = targetStatus.ToString(),
                    LockedStatus = PayrollStatus.Locked.ToString(),
                    ApprovedStatus = PayrollStatus.Approved.ToString(),
                    DisbursedStatus = PayrollStatus.Disbursed.ToString(),
                    ReviewerUserId = reviewerUserId,
                    Now = now
                },
                cancellationToken: cancellationToken));

        return rowsUpdated == 1;
    }

    public async Task<List<Payslip>> SearchPayslipsAsync(
        int? year = null,
        int? month = null,
        int? departmentId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var conditions = new List<string>();
        var parameters = new DynamicParameters();

        if (year.HasValue)
        {
            conditions.Add("r.PayrollMonth LIKE @YearPrefix");
            parameters.Add("YearPrefix", $"{year.Value:D4}-%");
        }

        if (month.HasValue)
        {
            conditions.Add("r.PayrollMonth LIKE @MonthSuffix");
            parameters.Add("MonthSuffix", $"%-{month.Value:D2}");
        }

        if (departmentId.HasValue)
        {
            conditions.Add("e.DepartmentId = @DepartmentId");
            parameters.Add("DepartmentId", departmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            conditions.Add(@"(
                LOWER(e.EmployeeCode) LIKE @Search OR
                LOWER(e.FirstName) LIKE @Search OR
                LOWER(e.LastName) LIKE @Search OR
                LOWER(e.FirstName + ' ' + e.LastName) LIKE @Search
            )");
            parameters.Add("Search", $"%{search.Trim().ToLowerInvariant()}%");
        }

        var whereClause = conditions.Count > 0
            ? "WHERE " + string.Join(" AND ", conditions)
            : string.Empty;

        var sql = $@"
SELECT
    p.Id, p.PayrollRunId, p.EmployeeId, p.TotalDays, p.PaidDays, p.LopDays,
    p.OvertimeHours, p.NightShifts, p.BasicAmount, p.HraAmount,
    p.SpecialAllowanceAmount, p.OvertimeAmount, p.NightAllowanceAmount,
    p.CustomEarningsAmount, p.CustomEarningsJson, p.GrossEarnings,
    p.PfAmount, p.EsiAmount, p.ProfessionalTaxAmount, p.TdsAmount,
    p.CustomDeductionsAmount, p.CustomDeductionsJson, p.TotalDeductions,
    p.NetPay, p.LopAmount, p.AttentionFlag, p.CreatedAt, p.UpdatedAt,
    r.Id, r.PayrollMonth, r.Status, r.TotalGrossEarnings, r.TotalDeductions,
    r.TotalNetPay, r.TotalLopAmount, r.LockedAt, r.ApprovedAt, r.DisbursedAt,
    r.ProcessedByUserId, r.CreatedAt, r.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.Payslips p
INNER JOIN dbo.PayrollRuns r ON p.PayrollRunId = r.Id
INNER JOIN dbo.Employees e ON p.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
{whereClause}
ORDER BY r.PayrollMonth DESC, e.EmployeeCode ASC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<Payslip, PayrollRun, Employee, Department, Payslip>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken),
            (payslip, payrollRun, employee, department) =>
            {
                employee.Department = department;
                payslip.PayrollRun = payrollRun;
                payslip.Employee = employee;
                return payslip;
            },
            splitOn: "Id,Id,Id");

        return rows.ToList();
    }

    public async Task<Payslip?> GetPayslipByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    p.Id, p.PayrollRunId, p.EmployeeId, p.TotalDays, p.PaidDays, p.LopDays,
    p.OvertimeHours, p.NightShifts, p.BasicAmount, p.HraAmount,
    p.SpecialAllowanceAmount, p.OvertimeAmount, p.NightAllowanceAmount,
    p.CustomEarningsAmount, p.CustomEarningsJson, p.GrossEarnings,
    p.PfAmount, p.EsiAmount, p.ProfessionalTaxAmount, p.TdsAmount,
    p.CustomDeductionsAmount, p.CustomDeductionsJson, p.TotalDeductions,
    p.NetPay, p.LopAmount, p.AttentionFlag, p.CreatedAt, p.UpdatedAt,
    r.Id, r.PayrollMonth, r.Status, r.TotalGrossEarnings, r.TotalDeductions,
    r.TotalNetPay, r.TotalLopAmount, r.LockedAt, r.ApprovedAt, r.DisbursedAt,
    r.ProcessedByUserId, r.CreatedAt, r.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.Payslips p
INNER JOIN dbo.PayrollRuns r ON p.PayrollRunId = r.Id
INNER JOIN dbo.Employees e ON p.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
WHERE p.Id = @Id;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<Payslip, PayrollRun, Employee, Department, Payslip>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken),
            (payslip, payrollRun, employee, department) =>
            {
                employee.Department = department;
                payslip.PayrollRun = payrollRun;
                payslip.Employee = employee;
                return payslip;
            },
            splitOn: "Id,Id,Id");

        return rows.FirstOrDefault();
    }

    private static async Task InsertPayslipsAsync(
        SqlConnection connection,
        System.Data.Common.DbTransaction transaction,
        int payrollRunId,
        List<Payslip> payslips,
        DateTime timestamp,
        CancellationToken cancellationToken)
    {
        const string insertPayslipSql = @"
INSERT INTO dbo.Payslips (
    PayrollRunId, EmployeeId, TotalDays, PaidDays, LopDays,
    OvertimeHours, NightShifts, BasicAmount, HraAmount,
    SpecialAllowanceAmount, OvertimeAmount, NightAllowanceAmount,
    CustomEarningsAmount, CustomEarningsJson, GrossEarnings,
    PfAmount, EsiAmount, ProfessionalTaxAmount, TdsAmount,
    CustomDeductionsAmount, CustomDeductionsJson, TotalDeductions,
    NetPay, LopAmount, AttentionFlag, CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (
    @PayrollRunId, @EmployeeId, @TotalDays, @PaidDays, @LopDays,
    @OvertimeHours, @NightShifts, @BasicAmount, @HraAmount,
    @SpecialAllowanceAmount, @OvertimeAmount, @NightAllowanceAmount,
    @CustomEarningsAmount, @CustomEarningsJson, @GrossEarnings,
    @PfAmount, @EsiAmount, @ProfessionalTaxAmount, @TdsAmount,
    @CustomDeductionsAmount, @CustomDeductionsJson, @TotalDeductions,
    @NetPay, @LopAmount, @AttentionFlag, @CreatedAt, @UpdatedAt);";

        foreach (var slip in payslips)
        {
            slip.PayrollRunId = payrollRunId;
            slip.CreatedAt = timestamp;
            slip.UpdatedAt = timestamp;

            slip.Id = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition(
                    insertPayslipSql,
                    slip,
                    transaction: transaction,
                    cancellationToken: cancellationToken));
        }
    }
}
