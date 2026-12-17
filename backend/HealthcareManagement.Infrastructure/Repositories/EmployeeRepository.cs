using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;
using HealthcareManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.Infrastructure.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly ApplicationDbContext _context;

    public EmployeeRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Employee?> GetByIdWithDepartmentAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<(List<Employee> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        int? departmentId,
        EmploymentStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.EmployeeCode.ToLower().Contains(term) ||
                e.FirstName.ToLower().Contains(term) ||
                e.LastName.ToLower().Contains(term) ||
                (e.FirstName + " " + e.LastName).ToLower().Contains(term));
        }

        if (departmentId.HasValue)
        {
            query = query.Where(e => e.DepartmentId == departmentId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(e => e.EmploymentStatus == status.Value);
        }

        var ordered = query.OrderBy(e => e.EmployeeCode);
        var totalCount = await ordered.CountAsync(cancellationToken);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsByEmployeeCodeAsync(
        string employeeCode,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        var lowerCode = employeeCode.ToLowerInvariant();
        var query = _context.Employees.AsNoTracking().Where(e => e.EmployeeCode.ToLower() == lowerCode);
        if (excludeEmployeeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeEmployeeId.Value);
        }
        return await query.AnyAsync(cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        var lowerEmail = email.ToLowerInvariant();
        var query = _context.Employees
            .AsNoTracking()
            .Where(e => e.Email != null && e.Email.ToLower() == lowerEmail);
        if (excludeEmployeeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeEmployeeId.Value);
        }
        return await query.AnyAsync(cancellationToken);
    }

    public async Task<Employee?> FindDuplicateIdentityAsync(
        string firstName,
        string lastName,
        string phone,
        DateOnly dateOfJoining,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        var lowerFirst = firstName.ToLowerInvariant();
        var lowerLast = lastName.ToLowerInvariant();

        var query = _context.Employees.AsNoTracking().Where(e =>
            e.FirstName.ToLower() == lowerFirst &&
            e.LastName.ToLower() == lowerLast &&
            e.Phone == phone &&
            e.DateOfJoining == dateOfJoining);

        if (excludeEmployeeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeEmployeeId.Value);
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ExistsByUserIdAsync(
        int userId,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Employees.AsNoTracking().Where(e => e.UserId == userId);
        if (excludeEmployeeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeEmployeeId.Value);
        }
        return await query.AnyAsync(cancellationToken);
    }

    public async Task<bool> DepartmentExistsAndActiveAsync(int departmentId, CancellationToken cancellationToken = default)
    {
        return await _context.Departments
            .AsNoTracking()
            .AnyAsync(d => d.Id == departmentId && d.IsActive, cancellationToken);
    }

    public async Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId && u.IsActive, cancellationToken);
    }

    public async Task<List<Department>> GetActiveDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Departments
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        _context.Employees.Update(employee);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
