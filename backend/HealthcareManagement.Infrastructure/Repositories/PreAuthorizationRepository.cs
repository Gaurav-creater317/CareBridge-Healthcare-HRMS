using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;
using HealthcareManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.Infrastructure.Repositories;

public class PreAuthorizationRepository : IPreAuthorizationRepository
{
    private readonly ApplicationDbContext _context;

    public PreAuthorizationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PreAuthorization?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.PreAuthorizations
            .AsNoTracking()
            .Include(pa => pa.Patient)
            .Include(pa => pa.InsuranceDetail)
            .Include(pa => pa.Documents)
            .FirstOrDefaultAsync(pa => pa.Id == id, cancellationToken);
    }

    public async Task<PreAuthorizationDocument?> GetDocumentAsync(
        int preAuthorizationId,
        int documentId,
        CancellationToken cancellationToken = default)
    {
        return await _context.PreAuthorizationDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                d => d.PreAuthorizationId == preAuthorizationId && d.Id == documentId,
                cancellationToken);
    }

    public async Task<(List<PreAuthorization> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        int? patientId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.PreAuthorizations
            .AsNoTracking()
            .Include(pa => pa.Patient)
            .Include(pa => pa.InsuranceDetail)
            .Include(pa => pa.Documents)
            .AsQueryable();

        if (patientId.HasValue)
        {
            query = query.Where(pa => pa.PatientId == patientId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(pa =>
                pa.RequestNumber.ToLower().Contains(term) ||
                pa.Patient.PatientCode.ToLower().Contains(term) ||
                pa.Patient.FirstName.ToLower().Contains(term) ||
                pa.Patient.LastName.ToLower().Contains(term) ||
                pa.InsuranceDetail.InsuranceProvider.ToLower().Contains(term) ||
                pa.RequestedProcedure.ToLower().Contains(term));
        }

        var ordered = query.OrderByDescending(pa => pa.CreatedAt);
        var totalCount = await ordered.CountAsync(cancellationToken);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<string> GenerateNextRequestNumberAsync(CancellationToken cancellationToken = default)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"PA-{year}-";

        var latestNumber = await _context.PreAuthorizations
            .AsNoTracking()
            .Where(pa => pa.RequestNumber.StartsWith(prefix))
            .OrderByDescending(pa => pa.Id)
            .Select(pa => pa.RequestNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var nextSeq = 1;
        if (!string.IsNullOrWhiteSpace(latestNumber))
        {
            var suffix = latestNumber[prefix.Length..];
            if (int.TryParse(suffix, out var parsed))
            {
                nextSeq = parsed + 1;
            }
        }

        return $"{prefix}{nextSeq:D4}";
    }

    public async Task<InsuranceDetail?> FindInsuranceAsync(
        int patientId,
        string policyNumber,
        CancellationToken cancellationToken = default)
    {
        var lowerPolicy = policyNumber.Trim().ToLowerInvariant();
        return await _context.InsuranceDetails
            .FirstOrDefaultAsync(
                i => i.PatientId == patientId && i.PolicyNumber.ToLower() == lowerPolicy,
                cancellationToken);
    }

    public async Task AddInsuranceAsync(InsuranceDetail insuranceDetail, CancellationToken cancellationToken = default)
    {
        _context.InsuranceDetails.Add(insuranceDetail);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddAsync(PreAuthorization preAuthorization, CancellationToken cancellationToken = default)
    {
        _context.PreAuthorizations.Add(preAuthorization);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.PreAuthorizations.CountAsync(cancellationToken);
    }

    public async Task<int> GetPendingCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.PreAuthorizations
            .CountAsync(pa => pa.Status == PreAuthorizationStatus.Pending, cancellationToken);
    }
}
