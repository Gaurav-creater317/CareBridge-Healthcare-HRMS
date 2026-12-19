using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;
using HealthcareManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.Infrastructure.Repositories;

public class LeaveRequestRepository : ILeaveRequestRepository
{
    private readonly ApplicationDbContext _context;

    public LeaveRequestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<LeaveRequest>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.LeaveRequests
            .AsNoTracking()
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .Include(l => l.ReviewedByUser)
            .OrderByDescending(l => l.CreatedAt)
            .ThenByDescending(l => l.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<LeaveRequest?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.LeaveRequests
            .AsNoTracking()
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .Include(l => l.ReviewedByUser)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
    }

    public async Task<bool> HasOverlappingRequestAsync(
        int employeeId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.LeaveRequests
            .AnyAsync(
                l => l.EmployeeId == employeeId
                    && (l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved)
                    && l.FromDate <= toDate
                    && l.ToDate >= fromDate,
                cancellationToken);
    }

    public async Task<List<Holiday>> GetHolidaysInRangeAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Holidays
            .AsNoTracking()
            .Where(h => h.Date >= fromDate && h.Date <= toDate)
            .OrderBy(h => h.Date)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(LeaveRequest leaveRequest, CancellationToken cancellationToken = default)
    {
        _context.LeaveRequests.Add(leaveRequest);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<(bool Transitioned, int MarkedCount, int PreservedCount, List<DateOnly> PreservedDates)> ApproveWithAttendanceTransactionAsync(
        int leaveRequestId,
        int reviewerUserId,
        string? reviewerNotes,
        IReadOnlyCollection<DateOnly> eligibleWorkingDates,
        CancellationToken cancellationToken = default)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var now = DateTime.UtcNow;

        var rowsUpdated = await _context.LeaveRequests
            .Where(l => l.Id == leaveRequestId && l.Status == LeaveStatus.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(l => l.Status, LeaveStatus.Approved)
                    .SetProperty(l => l.ReviewedByUserId, reviewerUserId)
                    .SetProperty(l => l.ReviewedAt, now)
                    .SetProperty(l => l.ReviewerNotes, reviewerNotes)
                    .SetProperty(l => l.UpdatedAt, now),
                cancellationToken);

        if (rowsUpdated != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return (false, 0, 0, new List<DateOnly>());
        }

        var leave = await _context.LeaveRequests
            .AsNoTracking()
            .FirstAsync(l => l.Id == leaveRequestId, cancellationToken);

        var dateList = eligibleWorkingDates.Distinct().OrderBy(d => d).ToList();
        var existingDates = new HashSet<DateOnly>();

        if (dateList.Count > 0)
        {
            var existingRecords = await _context.AttendanceRecords
                .AsNoTracking()
                .Where(a => a.EmployeeId == leave.EmployeeId && dateList.Contains(a.Date))
                .Select(a => a.Date)
                .ToListAsync(cancellationToken);

            existingDates = existingRecords.ToHashSet();
        }

        var newAttendanceRecords = new List<AttendanceRecord>();
        var preservedDates = new List<DateOnly>();

        foreach (var date in dateList)
        {
            if (existingDates.Contains(date))
            {
                preservedDates.Add(date);
                continue;
            }

            newAttendanceRecords.Add(new AttendanceRecord
            {
                EmployeeId = leave.EmployeeId,
                Date = date,
                Status = AttendanceStatus.PaidLeave,
                CheckInTime = null,
                CheckOutTime = null,
                WorkedHours = 0m,
                IsLate = false,
                IsManualOverride = true,
                Remarks = $"Approved {leave.LeaveType} leave (#{leave.Id})"
            });
        }

        if (newAttendanceRecords.Count > 0)
        {
            _context.AttendanceRecords.AddRange(newAttendanceRecords);
            await _context.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return (true, newAttendanceRecords.Count, preservedDates.Count, preservedDates);
    }

    public async Task<bool> TryRejectAsync(
        int leaveRequestId,
        int reviewerUserId,
        string reviewerNotes,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var rowsUpdated = await _context.LeaveRequests
            .Where(l => l.Id == leaveRequestId && l.Status == LeaveStatus.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(l => l.Status, LeaveStatus.Rejected)
                    .SetProperty(l => l.ReviewedByUserId, reviewerUserId)
                    .SetProperty(l => l.ReviewedAt, now)
                    .SetProperty(l => l.ReviewerNotes, reviewerNotes)
                    .SetProperty(l => l.UpdatedAt, now),
                cancellationToken);

        return rowsUpdated == 1;
    }
}
