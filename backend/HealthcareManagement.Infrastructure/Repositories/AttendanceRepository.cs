using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;
using HealthcareManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.Infrastructure.Repositories;

public class AttendanceRepository : IAttendanceRepository
{
    private readonly ApplicationDbContext _context;

    public AttendanceRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AttendanceRecord?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.AttendanceRecords
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<AttendanceRecord?> GetByEmployeeAndDateAsync(
        int employeeId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        return await _context.AttendanceRecords
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == date, cancellationToken);
    }

    public async Task<List<AttendanceRecord>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        return await _context.AttendanceRecords
            .AsNoTracking()
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .Where(a => a.Date == date)
            .OrderBy(a => a.Employee.EmployeeCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<AttendanceRecord>> GetByDateRangeAsync(
        DateOnly fromDate,
        DateOnly toDate,
        int? departmentId = null,
        AttendanceStatus? status = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AttendanceRecords
            .AsNoTracking()
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .Where(a => a.Date >= fromDate && a.Date <= toDate)
            .AsQueryable();

        if (departmentId.HasValue)
        {
            query = query.Where(a => a.Employee.DepartmentId == departmentId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(a =>
                a.Employee.EmployeeCode.ToLower().Contains(term) ||
                a.Employee.FirstName.ToLower().Contains(term) ||
                a.Employee.LastName.ToLower().Contains(term) ||
                (a.Employee.FirstName + " " + a.Employee.LastName).ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(a => a.Date)
            .ThenBy(a => a.Employee.EmployeeCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<AttendanceRecord>> GetByEmployeeAsync(
        int employeeId,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AttendanceRecords
            .AsNoTracking()
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .Where(a => a.EmployeeId == employeeId)
            .AsQueryable();

        if (fromDate.HasValue)
        {
            query = query.Where(a => a.Date >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(a => a.Date <= toDate.Value);
        }

        return await query
            .OrderByDescending(a => a.Date)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Employee>> GetActiveEmployeesWithDepartmentAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Where(e => e.EmploymentStatus == EmploymentStatus.Active)
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Employee>> GetAllEmployeesWithDepartmentAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync(cancellationToken);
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

    public async Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken = default)
    {
        _context.AttendanceRecords.Add(record);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<AttendanceRecord> records, CancellationToken cancellationToken = default)
    {
        _context.AttendanceRecords.AddRange(records);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(AttendanceRecord record, CancellationToken cancellationToken = default)
    {
        _context.AttendanceRecords.Update(record);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
