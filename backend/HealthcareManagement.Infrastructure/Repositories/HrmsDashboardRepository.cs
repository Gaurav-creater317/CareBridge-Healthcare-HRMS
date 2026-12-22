using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;
using HealthcareManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.Infrastructure.Repositories;

public class HrmsDashboardRepository : IHrmsDashboardRepository
{
    private readonly ApplicationDbContext _context;

    public HrmsDashboardRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Employee>> GetEmployeesWithDepartmentAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<AttendanceRecord>> GetAttendanceForDateAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        return await _context.AttendanceRecords
            .AsNoTracking()
            .Where(a => a.Date == date)
            .ToListAsync(cancellationToken);
    }

    public async Task<Holiday?> GetHolidayForDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        return await _context.Holidays
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Date == date, cancellationToken);
    }

    public async Task<int> GetPendingLeaveCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.LeaveRequests
            .AsNoTracking()
            .CountAsync(l => l.Status == LeaveStatus.Pending, cancellationToken);
    }

    public async Task<List<LeaveRequest>> GetRecentPendingLeavesAsync(
        int count,
        CancellationToken cancellationToken = default)
    {
        return await _context.LeaveRequests
            .AsNoTracking()
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .Where(l => l.Status == LeaveStatus.Pending)
            .OrderByDescending(l => l.CreatedAt)
            .ThenByDescending(l => l.Id)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<PayrollRun?> GetLatestPayrollRunAsync(CancellationToken cancellationToken = default)
    {
        return await _context.PayrollRuns
            .AsNoTracking()
            .OrderByDescending(p => p.PayrollMonth)
            .ThenByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<int> GetPayslipCountForRunAsync(int payrollRunId, CancellationToken cancellationToken = default)
    {
        return await _context.Payslips
            .AsNoTracking()
            .CountAsync(p => p.PayrollRunId == payrollRunId, cancellationToken);
    }
}
