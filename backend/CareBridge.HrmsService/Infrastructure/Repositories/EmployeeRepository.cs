using Dapper;
using CareBridge.HrmsService.Application.Interfaces;
using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Domain.Enums;
using CareBridge.HrmsService.Infrastructure.Data;

namespace CareBridge.HrmsService.Infrastructure.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public EmployeeRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Employee?> GetByIdWithDepartmentAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.Employees e
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
WHERE e.Id = @Id;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<Employee, Department, Employee>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken),
            (employee, department) =>
            {
                employee.Department = department;
                return employee;
            },
            splitOn: "Id");

        return rows.FirstOrDefault();
    }

    public async Task<(List<Employee> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        int? departmentId,
        EmploymentStatus? status,
        CancellationToken cancellationToken = default)
    {
        var conditions = new List<string>();
        var parameters = new DynamicParameters();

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

        if (departmentId.HasValue)
        {
            conditions.Add("e.DepartmentId = @DepartmentId");
            parameters.Add("DepartmentId", departmentId.Value);
        }

        if (status.HasValue)
        {
            conditions.Add("e.EmploymentStatus = @Status");
            parameters.Add("Status", status.Value.ToString());
        }

        var whereClause = conditions.Count > 0
            ? "WHERE " + string.Join(" AND ", conditions)
            : string.Empty;

        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var sql = $@"
SELECT COUNT(1)
FROM dbo.Employees e
{whereClause};

SELECT
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt
FROM dbo.Employees e
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
{whereClause}
ORDER BY e.EmployeeCode ASC
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        await using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var totalCount = await multi.ReadSingleAsync<int>();
        var items = multi.Read<Employee, Department, Employee>(
            (employee, department) =>
            {
                employee.Department = department;
                return employee;
            },
            splitOn: "Id").ToList();

        return (items, totalCount);
    }

    public async Task<bool> ExistsByEmployeeCodeAsync(
        string employeeCode,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT CASE WHEN EXISTS (
    SELECT 1
    FROM dbo.Employees
    WHERE LOWER(EmployeeCode) = @EmployeeCode
      AND (@ExcludeEmployeeId IS NULL OR Id <> @ExcludeEmployeeId)
) THEN 1 ELSE 0 END;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                sql,
                new
                {
                    EmployeeCode = employeeCode.ToLowerInvariant(),
                    ExcludeEmployeeId = excludeEmployeeId
                },
                cancellationToken: cancellationToken));
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT CASE WHEN EXISTS (
    SELECT 1
    FROM dbo.Employees
    WHERE Email IS NOT NULL
      AND LOWER(Email) = @Email
      AND (@ExcludeEmployeeId IS NULL OR Id <> @ExcludeEmployeeId)
) THEN 1 ELSE 0 END;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                sql,
                new
                {
                    Email = email.ToLowerInvariant(),
                    ExcludeEmployeeId = excludeEmployeeId
                },
                cancellationToken: cancellationToken));
    }

    public async Task<Employee?> FindDuplicateIdentityAsync(
        string firstName,
        string lastName,
        string phone,
        DateOnly dateOfJoining,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT TOP 1
    Id, EmployeeCode, FirstName, LastName, Email, Phone,
    Designation, DepartmentId, Shift, MonthlyGrossSalary,
    DateOfJoining, EmploymentStatus, UserId, CreatedAt, UpdatedAt
FROM dbo.Employees
WHERE LOWER(FirstName) = @FirstName
  AND LOWER(LastName) = @LastName
  AND Phone = @Phone
  AND DateOfJoining = @DateOfJoining
  AND (@ExcludeEmployeeId IS NULL OR Id <> @ExcludeEmployeeId);";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.QueryFirstOrDefaultAsync<Employee>(
            new CommandDefinition(
                sql,
                new
                {
                    FirstName = firstName.ToLowerInvariant(),
                    LastName = lastName.ToLowerInvariant(),
                    Phone = phone,
                    DateOfJoining = dateOfJoining,
                    ExcludeEmployeeId = excludeEmployeeId
                },
                cancellationToken: cancellationToken));
    }

    public async Task<bool> ExistsByUserIdAsync(
        int userId,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT CASE WHEN EXISTS (
    SELECT 1
    FROM dbo.Employees
    WHERE UserId = @UserId
      AND (@ExcludeEmployeeId IS NULL OR Id <> @ExcludeEmployeeId)
) THEN 1 ELSE 0 END;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                sql,
                new
                {
                    UserId = userId,
                    ExcludeEmployeeId = excludeEmployeeId
                },
                cancellationToken: cancellationToken));
    }

    public async Task<bool> DepartmentExistsAndActiveAsync(int departmentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT CASE WHEN EXISTS (
    SELECT 1
    FROM dbo.Departments
    WHERE Id = @DepartmentId AND IsActive = 1
) THEN 1 ELSE 0 END;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                sql,
                new { DepartmentId = departmentId },
                cancellationToken: cancellationToken));
    }

    public async Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT CASE WHEN EXISTS (
    SELECT 1
    FROM dbo.Users
    WHERE Id = @UserId AND IsActive = 1
) THEN 1 ELSE 0 END;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                sql,
                new { UserId = userId },
                cancellationToken: cancellationToken));
    }

    public async Task<List<Department>> GetActiveDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT Id, Name, Description, IsActive, CreatedAt, UpdatedAt
FROM dbo.Departments
WHERE IsActive = 1
ORDER BY Name ASC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<Department>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        employee.CreatedAt = now;
        employee.UpdatedAt = now;

        const string sql = @"
INSERT INTO dbo.Employees (
    EmployeeCode, FirstName, LastName, Email, Phone,
    Designation, DepartmentId, Shift, MonthlyGrossSalary,
    DateOfJoining, EmploymentStatus, UserId, CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (
    @EmployeeCode, @FirstName, @LastName, @Email, @Phone,
    @Designation, @DepartmentId, @Shift, @MonthlyGrossSalary,
    @DateOfJoining, @EmploymentStatus, @UserId, @CreatedAt, @UpdatedAt);";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        employee.Id = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new
                {
                    employee.EmployeeCode,
                    employee.FirstName,
                    employee.LastName,
                    employee.Email,
                    employee.Phone,
                    employee.Designation,
                    employee.DepartmentId,
                    Shift = employee.Shift.ToString(),
                    employee.MonthlyGrossSalary,
                    employee.DateOfJoining,
                    EmploymentStatus = employee.EmploymentStatus.ToString(),
                    employee.UserId,
                    employee.CreatedAt,
                    employee.UpdatedAt
                },
                cancellationToken: cancellationToken));
    }

    public async Task UpdateAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        employee.UpdatedAt = DateTime.UtcNow;

        const string sql = @"
UPDATE dbo.Employees
SET
    EmployeeCode = @EmployeeCode,
    FirstName = @FirstName,
    LastName = @LastName,
    Email = @Email,
    Phone = @Phone,
    Designation = @Designation,
    DepartmentId = @DepartmentId,
    Shift = @Shift,
    MonthlyGrossSalary = @MonthlyGrossSalary,
    DateOfJoining = @DateOfJoining,
    EmploymentStatus = @EmploymentStatus,
    UserId = @UserId,
    UpdatedAt = @UpdatedAt
WHERE Id = @Id;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    employee.Id,
                    employee.EmployeeCode,
                    employee.FirstName,
                    employee.LastName,
                    employee.Email,
                    employee.Phone,
                    employee.Designation,
                    employee.DepartmentId,
                    Shift = employee.Shift.ToString(),
                    employee.MonthlyGrossSalary,
                    employee.DateOfJoining,
                    EmploymentStatus = employee.EmploymentStatus.ToString(),
                    employee.UserId,
                    employee.UpdatedAt
                },
                cancellationToken: cancellationToken));
    }
}
