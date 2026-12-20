using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.Infrastructure.Repositories;

public class SalarySetupRepository : ISalarySetupRepository
{
    private readonly ApplicationDbContext _context;

    public SalarySetupRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SalaryConfiguration?> GetActiveConfigurationAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SalaryConfigurations
            .Where(s => s.IsActive)
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? await _context.SalaryConfigurations
                .OrderBy(s => s.Id)
                .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<SalaryConfiguration> CreateConfigurationAsync(
        SalaryConfiguration config,
        CancellationToken cancellationToken = default)
    {
        _context.SalaryConfigurations.Add(config);
        await _context.SaveChangesAsync(cancellationToken);
        return config;
    }

    public async Task UpdateConfigurationAsync(
        SalaryConfiguration config,
        CancellationToken cancellationToken = default)
    {
        _context.SalaryConfigurations.Update(config);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<SalaryComponent>> GetComponentsByConfigurationIdAsync(
        int salaryConfigurationId,
        CancellationToken cancellationToken = default)
    {
        return await _context.SalaryComponents
            .AsNoTracking()
            .Where(c => c.SalaryConfigurationId == salaryConfigurationId)
            .OrderBy(c => c.ComponentType)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<SalaryComponent?> GetComponentByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.SalaryComponents
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<bool> ComponentNameExistsAsync(
        int salaryConfigurationId,
        string name,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLowerInvariant();
        var query = _context.SalaryComponents
            .Where(c => c.SalaryConfigurationId == salaryConfigurationId && c.Name.ToLower() == normalized);

        if (excludeId.HasValue)
        {
            query = query.Where(c => c.Id != excludeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task AddComponentAsync(SalaryComponent component, CancellationToken cancellationToken = default)
    {
        _context.SalaryComponents.Add(component);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateComponentAsync(SalaryComponent component, CancellationToken cancellationToken = default)
    {
        _context.SalaryComponents.Update(component);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Employee>> GetEmployeesForSalaryAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync(cancellationToken);
    }
}
