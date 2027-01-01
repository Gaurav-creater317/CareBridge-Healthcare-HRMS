using CareBridge.IdentityService.Application.Interfaces;
using CareBridge.IdentityService.Domain.Entities;
using CareBridge.IdentityService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.IdentityService.Infrastructure.Repositories;

public class PracticeSettingRepository : IPracticeSettingRepository
{
    private readonly IdentityDbContext _context;

    public PracticeSettingRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<PracticeSetting?> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        return await _context.PracticeSettings
            .OrderBy(p => p.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PracticeSetting> CreateAsync(PracticeSetting setting, CancellationToken cancellationToken = default)
    {
        _context.PracticeSettings.Add(setting);
        await _context.SaveChangesAsync(cancellationToken);
        return setting;
    }

    public async Task UpdateAsync(PracticeSetting setting, CancellationToken cancellationToken = default)
    {
        _context.PracticeSettings.Update(setting);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
