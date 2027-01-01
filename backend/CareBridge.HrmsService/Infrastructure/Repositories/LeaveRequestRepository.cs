using Dapper;
using CareBridge.HrmsService.Application.Interfaces;
using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Domain.Enums;
using CareBridge.HrmsService.Infrastructure.Data;

namespace CareBridge.HrmsService.Infrastructure.Repositories;

public class LeaveRequestRepository : ILeaveRequestRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public LeaveRequestRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<LeaveRequest>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    l.Id, l.EmployeeId, l.LeaveType, l.FromDate, l.ToDate, l.Reason,
    l.Status, l.ReviewedByUserId, l.ReviewedAt, l.ReviewerNotes, l.CreatedAt, l.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt,
    u.Id, u.FullName, u.Username, u.Email, u.RoleId, u.IsActive, u.CreatedAt, u.UpdatedAt
FROM dbo.LeaveRequests l
INNER JOIN dbo.Employees e ON l.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
LEFT JOIN dbo.Users u ON l.ReviewedByUserId = u.Id
ORDER BY l.CreatedAt DESC, l.Id DESC;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<LeaveRequest, Employee, Department, User?, LeaveRequest>(
            new CommandDefinition(sql, cancellationToken: cancellationToken),
            (leaveRequest, employee, department, reviewedByUser) =>
            {
                employee.Department = department;
                leaveRequest.Employee = employee;
                leaveRequest.ReviewedByUser = reviewedByUser is not null && reviewedByUser.Id > 0
                    ? reviewedByUser
                    : null;
                return leaveRequest;
            },
            splitOn: "Id,Id,Id");

        return rows.ToList();
    }

    public async Task<LeaveRequest?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT
    l.Id, l.EmployeeId, l.LeaveType, l.FromDate, l.ToDate, l.Reason,
    l.Status, l.ReviewedByUserId, l.ReviewedAt, l.ReviewerNotes, l.CreatedAt, l.UpdatedAt,
    e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.Email, e.Phone,
    e.Designation, e.DepartmentId, e.Shift, e.MonthlyGrossSalary,
    e.DateOfJoining, e.EmploymentStatus, e.UserId, e.CreatedAt, e.UpdatedAt,
    d.Id, d.Name, d.Description, d.IsActive, d.CreatedAt, d.UpdatedAt,
    u.Id, u.FullName, u.Username, u.Email, u.RoleId, u.IsActive, u.CreatedAt, u.UpdatedAt
FROM dbo.LeaveRequests l
INNER JOIN dbo.Employees e ON l.EmployeeId = e.Id
INNER JOIN dbo.Departments d ON e.DepartmentId = d.Id
LEFT JOIN dbo.Users u ON l.ReviewedByUserId = u.Id
WHERE l.Id = @Id;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rows = await connection.QueryAsync<LeaveRequest, Employee, Department, User?, LeaveRequest>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken),
            (leaveRequest, employee, department, reviewedByUser) =>
            {
                employee.Department = department;
                leaveRequest.Employee = employee;
                leaveRequest.ReviewedByUser = reviewedByUser is not null && reviewedByUser.Id > 0
                    ? reviewedByUser
                    : null;
                return leaveRequest;
            },
            splitOn: "Id,Id,Id");

        return rows.FirstOrDefault();
    }

    public async Task<bool> HasOverlappingRequestAsync(
        int employeeId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT CASE WHEN EXISTS (
    SELECT 1
    FROM dbo.LeaveRequests
    WHERE EmployeeId = @EmployeeId
      AND Status IN (@PendingStatus, @ApprovedStatus)
      AND FromDate <= @ToDate
      AND ToDate >= @FromDate
) THEN 1 ELSE 0 END;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(
                sql,
                new
                {
                    EmployeeId = employeeId,
                    PendingStatus = LeaveStatus.Pending.ToString(),
                    ApprovedStatus = LeaveStatus.Approved.ToString(),
                    FromDate = fromDate,
                    ToDate = toDate
                },
                cancellationToken: cancellationToken));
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

    public async Task AddAsync(LeaveRequest leaveRequest, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        leaveRequest.CreatedAt = now;
        leaveRequest.UpdatedAt = now;

        const string sql = @"
INSERT INTO dbo.LeaveRequests (
    EmployeeId, LeaveType, FromDate, ToDate, Reason,
    Status, ReviewedByUserId, ReviewedAt, ReviewerNotes, CreatedAt, UpdatedAt)
OUTPUT INSERTED.Id
VALUES (
    @EmployeeId, @LeaveType, @FromDate, @ToDate, @Reason,
    @Status, @ReviewedByUserId, @ReviewedAt, @ReviewerNotes, @CreatedAt, @UpdatedAt);";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        leaveRequest.Id = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(
                sql,
                new
                {
                    leaveRequest.EmployeeId,
                    LeaveType = leaveRequest.LeaveType.ToString(),
                    leaveRequest.FromDate,
                    leaveRequest.ToDate,
                    leaveRequest.Reason,
                    Status = leaveRequest.Status.ToString(),
                    leaveRequest.ReviewedByUserId,
                    leaveRequest.ReviewedAt,
                    leaveRequest.ReviewerNotes,
                    leaveRequest.CreatedAt,
                    leaveRequest.UpdatedAt
                },
                cancellationToken: cancellationToken));
    }

    public async Task<(bool Transitioned, int MarkedCount, int PreservedCount, List<DateOnly> PreservedDates)> ApproveWithAttendanceTransactionAsync(
        int leaveRequestId,
        int reviewerUserId,
        string? reviewerNotes,
        IReadOnlyCollection<DateOnly> eligibleWorkingDates,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var now = DateTime.UtcNow;

            const string approveSql = @"
UPDATE dbo.LeaveRequests
SET
    Status = @ApprovedStatus,
    ReviewedByUserId = @ReviewerUserId,
    ReviewedAt = @Now,
    ReviewerNotes = @ReviewerNotes,
    UpdatedAt = @Now
WHERE Id = @Id AND Status = @PendingStatus;";

            var rowsUpdated = await connection.ExecuteAsync(
                new CommandDefinition(
                    approveSql,
                    new
                    {
                        Id = leaveRequestId,
                        ApprovedStatus = LeaveStatus.Approved.ToString(),
                        PendingStatus = LeaveStatus.Pending.ToString(),
                        ReviewerUserId = reviewerUserId,
                        ReviewerNotes = reviewerNotes,
                        Now = now
                    },
                    transaction: transaction,
                    cancellationToken: cancellationToken));

            if (rowsUpdated != 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                return (false, 0, 0, new List<DateOnly>());
            }

            const string fetchLeaveSql = @"
SELECT Id, EmployeeId, LeaveType
FROM dbo.LeaveRequests
WHERE Id = @Id;";

            var leave = await connection.QuerySingleAsync<LeaveRequest>(
                new CommandDefinition(
                    fetchLeaveSql,
                    new { Id = leaveRequestId },
                    transaction: transaction,
                    cancellationToken: cancellationToken));

            var dateList = eligibleWorkingDates.Distinct().OrderBy(d => d).ToList();
            var existingDates = new HashSet<DateOnly>();

            if (dateList.Count > 0)
            {
                var minDate = dateList[0];
                var maxDate = dateList[^1];

                const string existingAttendanceSql = @"
SELECT Date
FROM dbo.AttendanceRecords
WHERE EmployeeId = @EmployeeId
  AND Date >= @MinDate
  AND Date <= @MaxDate;";

                var fetchedDates = await connection.QueryAsync<DateOnly>(
                    new CommandDefinition(
                        existingAttendanceSql,
                        new
                        {
                            EmployeeId = leave.EmployeeId,
                            MinDate = minDate,
                            MaxDate = maxDate
                        },
                        transaction: transaction,
                        cancellationToken: cancellationToken));

                var requestedSet = dateList.ToHashSet();
                existingDates = fetchedDates.Where(d => requestedSet.Contains(d)).ToHashSet();
            }

            var markedCount = 0;
            var preservedDates = new List<DateOnly>();

            const string insertAttendanceSql = @"
INSERT INTO dbo.AttendanceRecords (
    EmployeeId, Date, Status, CheckInTime, CheckOutTime,
    WorkedHours, IsLate, IsManualOverride, Remarks, CreatedAt, UpdatedAt)
VALUES (
    @EmployeeId, @Date, @Status, @CheckInTime, @CheckOutTime,
    @WorkedHours, @IsLate, @IsManualOverride, @Remarks, @CreatedAt, @UpdatedAt);";

            foreach (var date in dateList)
            {
                if (existingDates.Contains(date))
                {
                    preservedDates.Add(date);
                    continue;
                }

                await connection.ExecuteAsync(
                    new CommandDefinition(
                        insertAttendanceSql,
                        new
                        {
                            EmployeeId = leave.EmployeeId,
                            Date = date,
                            Status = AttendanceStatus.PaidLeave.ToString(),
                            CheckInTime = (TimeOnly?)null,
                            CheckOutTime = (TimeOnly?)null,
                            WorkedHours = 0m,
                            IsLate = false,
                            IsManualOverride = true,
                            Remarks = $"Approved {leave.LeaveType} leave (#{leave.Id})",
                            CreatedAt = now,
                            UpdatedAt = now
                        },
                        transaction: transaction,
                        cancellationToken: cancellationToken));

                markedCount++;
            }

            await transaction.CommitAsync(cancellationToken);
            return (true, markedCount, preservedDates.Count, preservedDates);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> TryRejectAsync(
        int leaveRequestId,
        int reviewerUserId,
        string reviewerNotes,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        const string sql = @"
UPDATE dbo.LeaveRequests
SET
    Status = @RejectedStatus,
    ReviewedByUserId = @ReviewerUserId,
    ReviewedAt = @Now,
    ReviewerNotes = @ReviewerNotes,
    UpdatedAt = @Now
WHERE Id = @Id AND Status = @PendingStatus;";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var rowsUpdated = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    Id = leaveRequestId,
                    RejectedStatus = LeaveStatus.Rejected.ToString(),
                    PendingStatus = LeaveStatus.Pending.ToString(),
                    ReviewerUserId = reviewerUserId,
                    ReviewerNotes = reviewerNotes,
                    Now = now
                },
                cancellationToken: cancellationToken));

        return rowsUpdated == 1;
    }
}
