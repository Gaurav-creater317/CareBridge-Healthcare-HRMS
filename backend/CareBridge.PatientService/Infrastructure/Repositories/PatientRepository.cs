using CareBridge.PatientService.Application.Interfaces;
using CareBridge.PatientService.Domain.Entities;
using CareBridge.PatientService.Domain.Enums;
using CareBridge.PatientService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.PatientService.Infrastructure.Repositories;

public class PatientRepository : IPatientRepository
{
    private readonly PatientDbContext _context;

    public PatientRepository(PatientDbContext context)
    {
        _context = context;
    }

    public async Task<Patient?> GetByIdAsync(int id, bool includeInsurance = false, CancellationToken cancellationToken = default)
    {
        var query = _context.Patients.AsQueryable();
        if (includeInsurance)
        {
            query = query.Include(p => p.InsuranceDetails);
        }
        return await query.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<Patient?> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await _context.Patients
            .Include(p => p.InsuranceDetails)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
    }

    public async Task<Patient?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return await _context.Patients
            .Include(p => p.InsuranceDetails)
            .FirstOrDefaultAsync(p => p.Email.ToLower() == normalized, cancellationToken);
    }

    public async Task<Patient?> FindDuplicateAsync(
        string email,
        string firstName,
        string lastName,
        DateOnly dateOfBirth,
        string phoneNumber,
        int? excludePatientId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Patients.AsNoTracking().AsQueryable();

        if (excludePatientId.HasValue)
        {
            query = query.Where(p => p.Id != excludePatientId.Value);
        }

        var lowerEmail = email.ToLowerInvariant();
        var lowerFirst = firstName.ToLowerInvariant();
        var lowerLast = lastName.ToLowerInvariant();

        return await query.FirstOrDefaultAsync(
            p => p.Email.ToLower() == lowerEmail
                 || (p.FirstName.ToLower() == lowerFirst
                     && p.LastName.ToLower() == lowerLast
                     && p.DateOfBirth == dateOfBirth
                     && p.PhoneNumber == phoneNumber),
            cancellationToken);
    }

    public async Task<string> GenerateNextPatientCodeAsync(CancellationToken cancellationToken = default)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"PAT-{year}-";

        var latestCode = await _context.Patients
            .AsNoTracking()
            .Where(p => p.PatientCode.StartsWith(prefix))
            .OrderByDescending(p => p.Id)
            .Select(p => p.PatientCode)
            .FirstOrDefaultAsync(cancellationToken);

        var nextSeq = 1;
        if (!string.IsNullOrWhiteSpace(latestCode))
        {
            var suffix = latestCode[prefix.Length..];
            if (int.TryParse(suffix, out var parsed))
            {
                nextSeq = parsed + 1;
            }
        }

        return $"{prefix}{nextSeq:D4}";
    }

    public async Task<(List<Patient> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        PatientStatus? status,
        string? sortBy,
        string? sortDir,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Patients
            .AsNoTracking()
            .Include(p => p.InsuranceDetails)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(p =>
                p.PatientCode.ToLower().Contains(term) ||
                p.FirstName.ToLower().Contains(term) ||
                p.LastName.ToLower().Contains(term) ||
                (p.FirstName + " " + p.LastName).ToLower().Contains(term) ||
                p.PhoneNumber.ToLower().Contains(term) ||
                p.Email.ToLower().Contains(term));
        }

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        var isAscending = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        query = (sortBy?.ToLowerInvariant()) switch
        {
            "patientcode" => isAscending ? query.OrderBy(p => p.PatientCode) : query.OrderByDescending(p => p.PatientCode),
            "name" => isAscending
                ? query.OrderBy(p => p.FirstName).ThenBy(p => p.LastName)
                : query.OrderByDescending(p => p.FirstName).ThenByDescending(p => p.LastName),
            "dateofbirth" => isAscending ? query.OrderBy(p => p.DateOfBirth) : query.OrderByDescending(p => p.DateOfBirth),
            _ => isAscending ? query.OrderBy(p => p.CreatedAt) : query.OrderByDescending(p => p.CreatedAt)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<List<Patient>> SearchAsync(string queryText, int maxResults = 25, CancellationToken cancellationToken = default)
    {
        var term = queryText.Trim().ToLowerInvariant();
        return await _context.Patients
            .AsNoTracking()
            .Include(p => p.InsuranceDetails)
            .Where(p =>
                p.PatientCode.ToLower().Contains(term) ||
                p.FirstName.ToLower().Contains(term) ||
                p.LastName.ToLower().Contains(term) ||
                (p.FirstName + " " + p.LastName).ToLower().Contains(term) ||
                p.PhoneNumber.ToLower().Contains(term))
            .OrderByDescending(p => p.CreatedAt)
            .Take(maxResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Patients.CountAsync(cancellationToken);
    }

    public async Task<int> GetCountByStatusAsync(PatientStatus status, CancellationToken cancellationToken = default)
    {
        return await _context.Patients.CountAsync(p => p.Status == status, cancellationToken);
    }

    public async Task<int> GetCountRegisteredOnDateAsync(DateOnly utcDate, CancellationToken cancellationToken = default)
    {
        var start = utcDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = start.AddDays(1);
        return await _context.Patients
            .CountAsync(p => p.CreatedAt >= start && p.CreatedAt < end, cancellationToken);
    }

    public async Task<List<Patient>> GetRecentPatientsAsync(int count, CancellationToken cancellationToken = default)
    {
        return await _context.Patients
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<DateOnly, int>> GetDailyRegistrationCountsAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        var start = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = toDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var timestamps = await _context.Patients
            .AsNoTracking()
            .Where(p => p.CreatedAt >= start && p.CreatedAt < end)
            .Select(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

        return timestamps
            .GroupBy(dt => DateOnly.FromDateTime(dt))
            .ToDictionary(g => g.Key, g => g.Count());
    }

    public async Task AddAsync(Patient patient, CancellationToken cancellationToken = default)
    {
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Patient patient, CancellationToken cancellationToken = default)
    {
        _context.Patients.Update(patient);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<InsuranceDetail> FindOrCreateInsuranceAsync(
        int patientId,
        string provider,
        string policyNumber,
        string policyHolderName,
        CancellationToken cancellationToken = default)
    {
        var existing = await _context.InsuranceDetails
            .FirstOrDefaultAsync(i => i.PatientId == patientId && i.PolicyNumber == policyNumber, cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var detail = new InsuranceDetail
        {
            PatientId = patientId,
            InsuranceProvider = provider,
            PolicyNumber = policyNumber,
            PolicyHolderName = policyHolderName
        };

        _context.InsuranceDetails.Add(detail);
        await _context.SaveChangesAsync(cancellationToken);
        return detail;
    }

    public async Task<InsuranceDetail?> GetInsuranceByIdAsync(int insuranceId, CancellationToken cancellationToken = default)
    {
        return await _context.InsuranceDetails
            .AsNoTracking()
            .Include(i => i.Patient)
            .FirstOrDefaultAsync(i => i.Id == insuranceId, cancellationToken);
    }
}
