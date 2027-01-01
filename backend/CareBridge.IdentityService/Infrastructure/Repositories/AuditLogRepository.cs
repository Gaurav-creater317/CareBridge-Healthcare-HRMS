using CareBridge.IdentityService.Application.Interfaces;
using CareBridge.IdentityService.Domain.Entities;
using CareBridge.IdentityService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.IdentityService.Infrastructure.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly IdentityDbContext _context;

    public AuditLogRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<(List<AuditLog> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? action,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(a => a.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(a =>
                (a.ActorUsername != null && a.ActorUsername.ToLower().Contains(term)) ||
                (a.ActorRole != null && a.ActorRole.ToLower().Contains(term)) ||
                a.Action.ToLower().Contains(term) ||
                a.EntityType.ToLower().Contains(term) ||
                (a.Details != null && a.Details.ToLower().Contains(term)));
        }

        var ordered = query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id);
        var totalCount = await ordered.CountAsync(cancellationToken);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
