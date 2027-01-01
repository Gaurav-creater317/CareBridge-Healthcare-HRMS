using Dapper;
using CareBridge.HrmsService.Application.Interfaces;
using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Domain.Enums;
using CareBridge.HrmsService.Infrastructure.Data;

namespace CareBridge.HrmsService.Infrastructure.Repositories;

public class HrmsDashboardRepository : IHrmsDashboardRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public HrmsDashboardRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<Employee>> GetEmployeesWithDepartmentAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.Employees e
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id;";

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

    public async Task<List<AttendanceRecord>> GetAttendanceForDateAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    Id, EmployeeId, Date, Status, CheckInTime, CheckOutTime,
    WorkedHours, IsLate, IsManualOverride, Remarks, CreatedAt, UpdatedAt
FROM dbo.AttendanceRecords
WHERE Date = @Date;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<AttendanceRecord>(
            new CommandDefinition(sql, new { Date = date }, cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<Holiday?> GetHolidayForDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT TOP 1
    Id, Date, Name, CreatedAt, UpdatedAt
FROM dbo.Holidays
WHERE Date = @Date;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.QueryFirstOrDefaultAsync<Holiday>(
            new CommandDefinition(sql, new { Date = date }, cancellationToken: cancellationToken));
    }

    public async Task<int> GetPendingLeaveCountAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT COUNT(1)
FROM dbo.LeaveRequests
WHERE Status = @Status;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new { Status = LeaveStatus.Pending.ToString() },
                cancellationToken: cancellationToken));
    }

    public async Task<List<LeaveRequest>> GetRecentPendingLeavesAsync(
        int count,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT TOP (@Count)
    l.Id, l.EmployeeId, l.LeaveType, l.FromDate, l.ToDate, l.Reason,
    l.Status, l.ReviewedByUserId, l.ReviewedAt, l.ReviewerNotes, l.CreatedAt, l.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.LeaveRequests l
INNER JOIN dbo.Employees e ON l.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
WHERE l.Status = @Status
ORDER BY l.CreatedAt DESC, l.Id DESC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<LeaveRequest, Employee, Department, LeaveRequest>(
            new CommandDefinition(
                sql,
                new { Count = count, Status = LeaveStatus.Pending.ToString() },
                cancellationToken: cancellationToken),
            (leaveRequest, employee, department) =>
            {
                employee.Department = department;
                leaveRequest.Employee = employee;
                return leaveRequest;
            },
            splitOn: "Id,Id");

        return rows.ToList();
    }

    public async Task<PayrollRun?> GetLatestPayrollRunAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT TOP 1
    Id, PayrollMonth, Status, TotalGrossEarnings, TotalDeductions,
    TotalNetPay, TotalLopAmount, LockedAt, ApprovedAt, DisbursedAt,
    ProcessedByUserId, CreatedAt, UpdatedAt
FROM dbo.PayrollRuns
ORDER BY PayrollMonth DESC, CreatedAt DESC, Id DESC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.QueryFirstOrDefaultAsync<PayrollRun>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));
    }

    public async Task<int> GetPayslipCountForRunAsync(int payrollRunId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT COUNT(1)
FROM dbo.Payslips
WHERE PayrollRunId = @PayrollRunId;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new { PayrollRunId = payrollRunId },
                cancellationToken: cancellationToken));
    }
}
