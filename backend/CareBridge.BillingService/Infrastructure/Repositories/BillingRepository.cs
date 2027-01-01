using CareBridge.BillingService.Application.DTOs;
using CareBridge.BillingService.Application.Interfaces;
using CareBridge.BillingService.Domain.Entities;
using CareBridge.BillingService.Domain.Enums;
using CareBridge.BillingService.Infrastructure.Data;
using CareBridge.Shared.Exceptions;
using CareBridge.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.BillingService.Infrastructure.Repositories;

public class BillingRepository : IBillingRepository
{
    private readonly BillingDbContext _context;

    public BillingRepository(BillingDbContext context)
    {
        _context = context;
    }

    public async Task<PreAuthorization?> GetPreAuthByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.PreAuthorizations
            .Include(pa => pa.Documents)
            .FirstOrDefaultAsync(pa => pa.Id == id, cancellationToken);
    }

    public async Task<PreAuthorizationDocument?> GetDocumentAsync(int preAuthId, int documentId, CancellationToken cancellationToken = default)
    {
        return await _context.PreAuthorizationDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.PreAuthorizationId == preAuthId && d.Id == documentId, cancellationToken);
    }

    public async Task<(List<PreAuthorization> Items, int TotalCount)> GetPreAuthsPagedAsync(
        int page,
        int pageSize,
        string? search,
        int? patientId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.PreAuthorizations
            .AsNoTracking()
            .Include(pa => pa.Documents)
            .AsQueryable();

        if (patientId.HasValue)
        {
            query = query.Where(pa => pa.PatientId == patientId.Value);
        }

        var ordered = query.OrderByDescending(pa => pa.CreatedAt);
        var total = await ordered.CountAsync(cancellationToken);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task<string> GenerateNextPreAuthNumberAsync(CancellationToken cancellationToken = default)
    {
        var prefix = $"PA-{DateTime.UtcNow.Year}-";
        var latest = await _context.PreAuthorizations
            .AsNoTracking()
            .Where(pa => pa.RequestNumber.StartsWith(prefix))
            .OrderByDescending(pa => pa.Id)
            .Select(pa => pa.RequestNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var seq = 1;
        if (!string.IsNullOrWhiteSpace(latest) && int.TryParse(latest[prefix.Length..], out var parsed))
        {
            seq = parsed + 1;
        }
        return $"{prefix}{seq:D4}";
    }

    public async Task AddPreAuthAsync(PreAuthorization preAuth, CancellationToken cancellationToken = default)
    {
        _context.PreAuthorizations.Add(preAuth);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdatePreAuthAsync(PreAuthorization preAuth, CancellationToken cancellationToken = default)
    {
        _context.PreAuthorizations.Update(preAuth);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<(int PendingCount, int TotalCount)> GetPreAuthCountsAsync(CancellationToken cancellationToken = default)
    {
        var total = await _context.PreAuthorizations.CountAsync(cancellationToken);
        var pending = await _context.PreAuthorizations.CountAsync(pa => pa.Status == PreAuthorizationStatus.Pending, cancellationToken);
        return (pending, total);
    }

    public async Task<Claim?> GetClaimByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Claims
            .Include(c => c.Payments)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<(List<Claim> Items, int TotalCount)> GetClaimsPagedAsync(
        int page,
        int pageSize,
        int? patientId,
        string? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Claims
            .AsNoTracking()
            .Include(c => c.Payments)
            .AsQueryable();

        if (patientId.HasValue)
        {
            query = query.Where(c => c.PatientId == patientId.Value);
        }
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ClaimStatus>(status, true, out var parsed))
        {
            query = query.Where(c => c.Status == parsed);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(c =>
                c.ClaimNumber.ToLower().Contains(term) ||
                c.PatientName.ToLower().Contains(term) ||
                c.PatientCode.ToLower().Contains(term) ||
                c.PayerName.ToLower().Contains(term));
        }

        var ordered = query.OrderByDescending(c => c.ServiceDate).ThenByDescending(c => c.Id);
        var total = await ordered.CountAsync(cancellationToken);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task<string> GenerateNextClaimNumberAsync(CancellationToken cancellationToken = default)
    {
        var prefix = $"CLM-{DateTime.UtcNow.Year}-";
        var latest = await _context.Claims
            .AsNoTracking()
            .Where(c => c.ClaimNumber.StartsWith(prefix))
            .OrderByDescending(c => c.Id)
            .Select(c => c.ClaimNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var seq = 1;
        if (!string.IsNullOrWhiteSpace(latest) && int.TryParse(latest[prefix.Length..], out var parsed))
        {
            seq = parsed + 1;
        }
        return $"{prefix}{seq:D4}";
    }

    public async Task AddClaimAsync(Claim claim, CancellationToken cancellationToken = default)
    {
        _context.Claims.Add(claim);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddPaymentAndUpdateClaimAsync(Payment payment, Claim claim, CancellationToken cancellationToken = default)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);
        _context.Payments.Add(payment);
        _context.Claims.Update(claim);
        await _context.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task UpdateClaimAsync(Claim claim, CancellationToken cancellationToken = default)
    {
        _context.Claims.Update(claim);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<BillingSummaryDto> GetBillingSummaryAsync(CancellationToken cancellationToken = default)
    {
        var claims = await _context.Claims.AsNoTracking().ToListAsync(cancellationToken);
        var (pendingPreAuth, totalPreAuth) = await GetPreAuthCountsAsync(cancellationToken);

        var submitted = claims.Where(c => c.Status == ClaimStatus.Submitted).ToList();
        var paid = claims.Where(c => c.Status == ClaimStatus.Paid).ToList();
        var denied = claims.Where(c => c.Status == ClaimStatus.Denied).ToList();
        var inProcess = claims.Where(c => c.Status == ClaimStatus.InProcess).ToList();

        return new BillingSummaryDto
        {
            SubmittedCount = submitted.Count,
            SubmittedAmount = submitted.Sum(c => c.BilledAmount),
            PaidCount = paid.Count,
            PaidAmount = paid.Sum(c => c.PaidAmount),
            DeniedCount = denied.Count,
            DeniedAmount = denied.Sum(c => c.BilledAmount),
            InProcessCount = inProcess.Count,
            InProcessAmount = inProcess.Sum(c => c.BilledAmount - c.PaidAmount),
            PendingPreAuthorizations = pendingPreAuth,
            TotalPreAuthorizations = totalPreAuth,
            OutstandingBalance = claims.Where(c => c.Status != ClaimStatus.Denied).Sum(c => Math.Max(0m, c.BilledAmount - c.PaidAmount))
        };
    }
}

public class LocalFileStorageService : IFileStorageService
{
    private readonly string _storageFolder;

    public LocalFileStorageService(IConfiguration configuration)
    {
        var configuredPath = configuration["FileUploadSettings:StoragePath"];
        _storageFolder = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "uploads")
            : Path.GetFullPath(configuredPath);

        Directory.CreateDirectory(_storageFolder);
    }

    public async Task<string> SaveFileAsync(UploadedFileDto file, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(file.FileName);
        var safeFileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_storageFolder, safeFileName);

        await using var destination = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write);
        if (file.Content.CanSeek)
        {
            file.Content.Position = 0;
        }
        await file.Content.CopyToAsync(destination, cancellationToken);
        return safeFileName;
    }

    public Task<Stream> OpenReadAsync(string storedFileName, CancellationToken cancellationToken = default)
    {
        var fileNameOnly = Path.GetFileName(storedFileName);
        var fullPath = Path.Combine(_storageFolder, fileNameOnly);

        if (!File.Exists(fullPath))
        {
            throw new NotFoundException("Stored document file could not be located.");
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult(stream);
    }
}
