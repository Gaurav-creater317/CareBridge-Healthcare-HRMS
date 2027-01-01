using Dapper;
using CareBridge.HrmsService.Application.Interfaces;
using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Domain.Enums;
using CareBridge.HrmsService.Infrastructure.Data;

namespace CareBridge.HrmsService.Infrastructure.Repositories;

public class AttendanceRepository : IAttendanceRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public AttendanceRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<AttendanceRecord?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    a.Id, a.EmployeeId, a.Date, a.Status, a.CheckInTime, a.CheckOutTime,
    a.WorkedHours, a.IsLate, a.IsManualOverride, a.Remarks, a.CreatedAt, a.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.AttendanceRecords a
INNER JOIN dbo.Employees e ON a.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
WHERE a.Id = @Id;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<AttendanceRecord, Employee, Department, AttendanceRecord>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken),
            (record, employee, department) =>
            {
                employee.Department = department;
                record.Employee = employee;
                return record;
            },
            splitOn: "Id,Id");

        return rows.FirstOrDefault();
    }

    public async Task<AttendanceRecord?> GetByEmployeeAndDateAsync(
        int employeeId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    a.Id, a.EmployeeId, a.Date, a.Status, a.CheckInTime, a.CheckOutTime,
    a.WorkedHours, a.IsLate, a.IsManualOverride, a.Remarks, a.CreatedAt, a.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.AttendanceRecords a
INNER JOIN dbo.Employees e ON a.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
WHERE a.EmployeeId = @EmployeeId AND a.Date = @Date;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<AttendanceRecord, Employee, Department, AttendanceRecord>(
            new CommandDefinition(
                sql,
                new { EmployeeId = employeeId, Date = date },
                cancellationToken: cancellationToken),
            (record, employee, department) =>
            {
                employee.Department = department;
                record.Employee = employee;
                return record;
            },
            splitOn: "Id,Id");

        return rows.FirstOrDefault();
    }

    public async Task<List<AttendanceRecord>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    a.Id, a.EmployeeId, a.Date, a.Status, a.CheckInTime, a.CheckOutTime,
    a.WorkedHours, a.IsLate, a.IsManualOverride, a.Remarks, a.CreatedAt, a.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.AttendanceRecords a
INNER JOIN dbo.Employees e ON a.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
WHERE a.Date = @Date
ORDER BY e.EmployeeCode ASC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<AttendanceRecord, Employee, Department, AttendanceRecord>(
            new CommandDefinition(sql, new { Date = date }, cancellationToken: cancellationToken),
            (record, employee, department) =>
            {
                employee.Department = department;
                record.Employee = employee;
                return record;
            },
            splitOn: "Id,Id");

        return rows.ToList();
    }

    public async Task<List<AttendanceRecord>> GetByDateRangeAsync(
        DateOnly fromDate,
        DateOnly toDate,
        int? departmentId = null,
        AttendanceStatus? status = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var conditions = new List<string>
        {
            "a.Date >= @FromDate",
            "a.Date <= @ToDate"
        };
        var parameters = new DynamicParameters();
        parameters.Add("FromDate", fromDate);
        parameters.Add("ToDate", toDate);

        if (departmentId.HasValue)
        {
            conditions.Add("e.DepartmentId = @DepartmentId");
            parameters.Add("DepartmentId", departmentId.Value);
        }

        if (status.HasValue)
        {
            conditions.Add("a.Status = @Status");
            parameters.Add("Status", status.Value.ToString());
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

        var whereClause = "WHERE " + string.Join(" AND ", conditions);

        var sql = $@"
SELECT
    a.Id, a.EmployeeId, a.Date, a.Status, a.CheckInTime, a.CheckOutTime,
    a.WorkedHours, a.IsLate, a.IsManualOverride, a.Remarks, a.CreatedAt, a.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.AttendanceRecords a
INNER JOIN dbo.Employees e ON a.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
{whereClause}
ORDER BY a.Date DESC, e.EmployeeCode ASC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<AttendanceRecord, Employee, Department, AttendanceRecord>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken),
            (record, employee, department) =>
            {
                employee.Department = department;
                record.Employee = employee;
                return record;
            },
            splitOn: "Id,Id");

        return rows.ToList();
    }

    public async Task<List<AttendanceRecord>> GetByEmployeeAsync(
        int employeeId,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var conditions = new List<string> { "a.EmployeeId = @EmployeeId" };
        var parameters = new DynamicParameters();
        parameters.Add("EmployeeId", employeeId);

        if (fromDate.HasValue)
        {
            conditions.Add("a.Date >= @FromDate");
            parameters.Add("FromDate", fromDate.Value);
        }

        if (toDate.HasValue)
        {
            conditions.Add("a.Date <= @ToDate");
            parameters.Add("ToDate", toDate.Value);
        }

        var whereClause = "WHERE " + string.Join(" AND ", conditions);

        var sql = $@"
SELECT
    a.Id, a.EmployeeId, a.Date, a.Status, a.CheckInTime, a.CheckOutTime,
    a.WorkedHours, a.IsLate, a.IsManualOverride, a.Remarks, a.CreatedAt, a.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.AttendanceRecords a
INNER JOIN dbo.Employees e ON a.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
{whereClause}
ORDER BY a.Date DESC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<AttendanceRecord, Employee, Department, AttendanceRecord>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken),
            (record, employee, department) =>
            {
                employee.Department = department;
                record.Employee = employee;
                return record;
            },
            splitOn: "Id,Id");

        return rows.ToList();
    }

    public async Task<List<Employee>> GetActiveEmployeesWithDepartmentAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.Employees e
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
WHERE e.EmploymentStatus = @Status
ORDER BY e.EmployeeCode ASC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<Employee, Department, Employee>(
            new CommandDefinition(
                sql,
                new { Status = EmploymentStatus.Active.ToString() },
                cancellationToken: cancellationToken),
            (employee, department) =>
            {
                employee.Department = department;
                return employee;
            },
            splitOn: "Id");

        return rows.ToList();
    }

    public async Task<List<Employee>> GetAllEmployeesWithDepartmentAsync(CancellationToken cancellationToken = default)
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

    public async Task<List<Holiday>> GetHolidaysInRangeAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT Id, Date, Name, CreatedAt, UpdatedAt
FROM dbo.Holidays
WHERE Date >= @FromDate AND Date <= @ToDate
ORDER BY Date ASC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<Holiday>(
            new CommandDefinition(
                sql,
                new { FromDate = fromDate, ToDate = toDate },
                cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        record.CreatedAt = now;
        record.UpdatedAt = now;

        const string sql = @"
INSERT INTO dbo.AttendanceRecords (
    EmployeeId, Date, Status, CheckInTime, CheckOutTime,
    WorkedHours, IsLate, IsManualOverride, Remarks, CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (
    @EmployeeId, @Date, @Status, @CheckInTime, @CheckOutTime,
    @WorkedHours, @IsLate, @IsManualOverride, @Remarks, @CreatedAt, @UpdatedAt);";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        record.Id = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new
                {
                    record.EmployeeId,
                    record.Date,
                    Status = record.Status.ToString(),
                    record.CheckInTime,
                    record.CheckOutTime,
                    record.WorkedHours,
                    record.IsLate,
                    record.IsManualOverride,
                    record.Remarks,
                    record.CreatedAt,
                    record.UpdatedAt
                },
                cancellationToken: cancellationToken));
    }

    public async Task AddRangeAsync(IEnumerable<AttendanceRecord> records, CancellationToken cancellationToken = default)
    {
        var recordList = records.ToList();
        if (recordList.Count == 0)
        {
            return;
        }

        const string sql = @"
INSERT INTO dbo.AttendanceRecords (
    EmployeeId, Date, Status, CheckInTime, CheckOutTime,
    WorkedHours, IsLate, IsManualOverride, Remarks, CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (
    @EmployeeId, @Date, @Status, @CheckInTime, @CheckOutTime,
    @WorkedHours, @IsLate, @IsManualOverride, @Remarks, @CreatedAt, @UpdatedAt);";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var now = DateTime.UtcNow;
            foreach (var record in recordList)
            {
                record.CreatedAt = now;
                record.UpdatedAt = now;

                record.Id = await connection.ExecuteScalarAsync<int>(
                    new CommandDefinition(
                        sql,
                        new
                        {
                            record.EmployeeId,
                            record.Date,
                            Status = record.Status.ToString(),
                            record.CheckInTime,
                            record.CheckOutTime,
                            record.WorkedHours,
                            record.IsLate,
                            record.IsManualOverride,
                            record.Remarks,
                            record.CreatedAt,
                            record.UpdatedAt
                        },
                        transaction: transaction,
                        cancellationToken: cancellationToken));
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task UpdateAsync(AttendanceRecord record, CancellationToken cancellationToken = default)
    {
        record.UpdatedAt = DateTime.UtcNow;

        const string sql = @"
UPDATE dbo.AttendanceRecords
SET
    Status = @Status,
    CheckInTime = @CheckInTime,
    CheckOutTime = @CheckOutTime,
    WorkedHours = @WorkedHours,
    IsLate = @IsLate,
    IsManualOverride = @IsManualOverride,
    Remarks = @Remarks,
    UpdatedAt = @UpdatedAt
WHERE Id = @Id;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    record.Id,
                    Status = record.Status.ToString(),
                    record.CheckInTime,
                    record.CheckOutTime,
                    record.WorkedHours,
                    record.IsLate,
                    record.IsManualOverride,
                    record.Remarks,
                    record.UpdatedAt
                },
                cancellationToken: cancellationToken));
    }
}
