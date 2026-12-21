using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;
using HealthcareManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.Infrastructure.Repositories;

public class PayrollRepository : IPayrollRepository
{
    private readonly ApplicationDbContext _context;

    public PayrollRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<PayrollRun>> GetAllRunsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.PayrollRuns
            .AsNoTracking()
            .Include(r => r.ProcessedByUser)
            .Include(r => r.Payslips)
            .OrderByDescending(r => r.PayrollMonth)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<PayrollRun?> GetRunByIdWithPayslipsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.PayrollRuns
            .AsNoTracking()
            .Include(r => r.ProcessedByUser)
            .Include(r => r.Payslips)
            .ThenInclude(p => p.Employee)
            .ThenInclude(e => e.Department)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<PayrollRun?> GetRunByMonthAsync(string payrollMonth, CancellationToken cancellationToken = default)
    {
        return await _context.PayrollRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.PayrollMonth == payrollMonth, cancellationToken);
    }

    public async Task<List<Employee>> GetEligibleEmployeesForPeriodAsync(
        DateOnly monthEnd,
        CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Where(e =>
                (e.EmploymentStatus == EmploymentStatus.Active || e.EmploymentStatus == EmploymentStatus.OnLeave) &&
                e.DateOfJoining <= monthEnd)
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<AttendanceRecord>> GetAttendanceForMonthAsync(
        DateOnly monthStart,
        DateOnly monthEnd,
        CancellationToken cancellationToken = default)
    {
        return await _context.AttendanceRecords
            .AsNoTracking()
            .Where(a => a.Date >= monthStart && a.Date <= monthEnd)
            .ToListAsync(cancellationToken);
    }

    public async Task<PayrollRun> CreatePayrollRunWithPayslipsAsync(
        PayrollRun payrollRun,
        List<Payslip> payslips,
        CancellationToken cancellationToken = default)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        _context.PayrollRuns.Add(payrollRun);
        await _context.SaveChangesAsync(cancellationToken);

        foreach (var slip in payslips)
        {
            slip.PayrollRunId = payrollRun.Id;
        }

        _context.Payslips.AddRange(payslips);
        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return payrollRun;
    }

    public async Task<bool> ReplaceDraftPayslipsAsync(
        PayrollRun updatedRun,
        List<Payslip> newPayslips,
        CancellationToken cancellationToken = default)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var now = DateTime.UtcNow;

        var rowsUpdated = await _context.PayrollRuns
            .Where(r => r.Id == updatedRun.Id && r.Status == PayrollStatus.Draft)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(r => r.TotalGrossEarnings, updatedRun.TotalGrossEarnings)
                    .SetProperty(r => r.TotalDeductions, updatedRun.TotalDeductions)
                    .SetProperty(r => r.TotalNetPay, updatedRun.TotalNetPay)
                    .SetProperty(r => r.TotalLopAmount, updatedRun.TotalLopAmount)
                    .SetProperty(r => r.ProcessedByUserId, updatedRun.ProcessedByUserId)
                    .SetProperty(r => r.UpdatedAt, now),
                cancellationToken);

        if (rowsUpdated != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await _context.Payslips
            .Where(p => p.PayrollRunId == updatedRun.Id)
            .ExecuteDeleteAsync(cancellationToken);

        foreach (var slip in newPayslips)
        {
            slip.PayrollRunId = updatedRun.Id;
        }

        _context.Payslips.AddRange(newPayslips);
        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> TryTransitionRunStatusAsync(
        int payrollRunId,
        PayrollStatus expectedCurrentStatus,
        PayrollStatus targetStatus,
        int reviewerUserId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var rowsUpdated = await _context.PayrollRuns
            .Where(r => r.Id == payrollRunId && r.Status == expectedCurrentStatus)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(r => r.Status, targetStatus)
                    .SetProperty(r => r.ProcessedByUserId, reviewerUserId)
                    .SetProperty(r => r.LockedAt, r => targetStatus == PayrollStatus.Locked ? now : r.LockedAt)
                    .SetProperty(r => r.ApprovedAt, r => targetStatus == PayrollStatus.Approved ? now : r.ApprovedAt)
                    .SetProperty(r => r.DisbursedAt, r => targetStatus == PayrollStatus.Disbursed ? now : r.DisbursedAt)
                    .SetProperty(r => r.UpdatedAt, now),
                cancellationToken);

        return rowsUpdated == 1;
    }

    public async Task<List<Payslip>> SearchPayslipsAsync(
        int? year = null,
        int? month = null,
        int? departmentId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Payslips
            .AsNoTracking()
            .Include(p => p.PayrollRun)
            .Include(p => p.Employee)
            .ThenInclude(e => e.Department)
            .AsQueryable();

        if (year.HasValue)
        {
            var prefix = $"{year.Value:D4}-";
            query = query.Where(p => p.PayrollRun.PayrollMonth.StartsWith(prefix));
        }

        if (month.HasValue)
        {
            var suffix = $"-{month.Value:D2}";
            query = query.Where(p => p.PayrollRun.PayrollMonth.EndsWith(suffix));
        }

        if (departmentId.HasValue)
        {
            query = query.Where(p => p.Employee.DepartmentId == departmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(p =>
                p.Employee.EmployeeCode.ToLower().Contains(term) ||
                p.Employee.FirstName.ToLower().Contains(term) ||
                p.Employee.LastName.ToLower().Contains(term) ||
                (p.Employee.FirstName + " " + p.Employee.LastName).ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(p => p.PayrollRun.PayrollMonth)
            .ThenBy(p => p.Employee.EmployeeCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<Payslip?> GetPayslipByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Payslips
            .AsNoTracking()
            .Include(p => p.PayrollRun)
            .Include(p => p.Employee)
            .ThenInclude(e => e.Department)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }
}
