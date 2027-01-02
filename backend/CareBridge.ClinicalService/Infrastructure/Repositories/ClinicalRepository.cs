using CareBridge.ClinicalService.Application.DTOs;
using CareBridge.ClinicalService.Application.Interfaces;
using CareBridge.ClinicalService.Domain.Entities;
using CareBridge.ClinicalService.Domain.Enums;
using CareBridge.ClinicalService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CareBridge.ClinicalService.Infrastructure.Repositories;

public class ClinicalRepository : IClinicalRepository
{
    private readonly ClinicalDbContext _context;

    public ClinicalRepository(ClinicalDbContext context)
    {
        _context = context;
    }

    public async Task<Encounter?> GetEncounterByIdAsync(int id, bool includeDetails = false, CancellationToken cancellationToken = default)
    {
        var query = _context.Encounters.AsQueryable();
        if (includeDetails)
        {
            query = query
                .Include(e => e.Vitals)
                .Include(e => e.SoapNote)
                .Include(e => e.Prescriptions);
        }
        return await query.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<(List<Encounter> Items, int TotalCount)> GetEncountersPagedAsync(
        int page,
        int pageSize,
        string? status,
        int? patientId,
        int? providerUserId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Encounters
            .AsNoTracking()
            .Include(e => e.Vitals)
            .Include(e => e.SoapNote)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<EncounterStatus>(status, true, out var parsed))
        {
            query = query.Where(e => e.Status == parsed);
        }
        if (patientId.HasValue)
        {
            query = query.Where(e => e.PatientId == patientId.Value);
        }
        if (providerUserId.HasValue)
        {
            query = query.Where(e => e.ProviderUserId == providerUserId.Value);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.EncounterCode.ToLower().Contains(term) ||
                e.PatientName.ToLower().Contains(term) ||
                e.PatientCode.ToLower().Contains(term) ||
                e.ProviderName.ToLower().Contains(term));
        }

        var ordered = query.OrderByDescending(e => e.EncounterDate).ThenByDescending(e => e.Id);
        var total = await ordered.CountAsync(cancellationToken);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task<string> GenerateNextEncounterCodeAsync(CancellationToken cancellationToken = default)
    {
        var prefix = $"ENC-{DateTime.UtcNow.Year}-";
        var latest = await _context.Encounters
            .AsNoTracking()
            .Where(e => e.EncounterCode.StartsWith(prefix))
            .OrderByDescending(e => e.Id)
            .Select(e => e.EncounterCode)
            .FirstOrDefaultAsync(cancellationToken);

        var seq = 1;
        if (!string.IsNullOrWhiteSpace(latest) && int.TryParse(latest[prefix.Length..], out var parsed))
        {
            seq = parsed + 1;
        }
        return $"{prefix}{seq:D4}";
    }

    public async Task AddEncounterAsync(Encounter encounter, CancellationToken cancellationToken = default)
    {
        _context.Encounters.Add(encounter);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateEncounterAsync(Encounter encounter, CancellationToken cancellationToken = default)
    {
        _context.Encounters.Update(encounter);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Vital>> GetVitalsByEncounterAsync(int encounterId, CancellationToken cancellationToken = default)
    {
        return await _context.Vitals
            .AsNoTracking()
            .Where(v => v.EncounterId == encounterId)
            .OrderByDescending(v => v.RecordedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddVitalAsync(Vital vital, CancellationToken cancellationToken = default)
    {
        _context.Vitals.Add(vital);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<SoapNote?> GetSoapNoteByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.SoapNotes
            .Include(s => s.Encounter)
                .ThenInclude(e => e.Vitals)
            .Include(s => s.Amendments)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<SoapNote?> GetSoapNoteByEncounterIdAsync(int encounterId, CancellationToken cancellationToken = default)
    {
        return await _context.SoapNotes
            .Include(s => s.Encounter)
                .ThenInclude(e => e.Vitals)
            .Include(s => s.Amendments)
            .FirstOrDefaultAsync(s => s.EncounterId == encounterId, cancellationToken);
    }

    public async Task<(List<SoapNote> Items, int TotalCount)> GetSoapNotesPagedAsync(
        int page,
        int pageSize,
        string? status,
        string? search,
        int? providerUserId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SoapNotes
            .AsNoTracking()
            .Include(s => s.Encounter)
                .ThenInclude(e => e.Vitals)
            .Include(s => s.Amendments)
            .AsQueryable();

        if (providerUserId.HasValue)
        {
            query = query.Where(s => s.Encounter.ProviderUserId == providerUserId.Value);
        }
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<SoapNoteStatus>(status, true, out var parsed))
        {
            query = query.Where(s => s.Status == parsed);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(s =>
                s.Encounter.PatientName.ToLower().Contains(term) ||
                s.Encounter.EncounterCode.ToLower().Contains(term) ||
                s.Assessment.ToLower().Contains(term));
        }

        var ordered = query.OrderByDescending(s => s.UpdatedAt);
        var total = await ordered.CountAsync(cancellationToken);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task<List<Encounter>> GetSignedEncountersForPatientAsync(int patientId, CancellationToken cancellationToken = default)
    {
        return await _context.Encounters
            .AsNoTracking()
            .Include(e => e.Vitals)
            .Include(e => e.Prescriptions)
            .Include(e => e.SoapNote!)
                .ThenInclude(s => s.Amendments)
            .Where(e => e.PatientId == patientId && e.SoapNote != null && e.SoapNote.Status == SoapNoteStatus.Signed && e.SoapNote.IsLocked)
            .OrderByDescending(e => e.EncounterDate)
            .ToListAsync(cancellationToken);
    }

    public async Task AddSoapNoteAsync(SoapNote note, CancellationToken cancellationToken = default)
    {
        _context.SoapNotes.Add(note);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateSoapNoteAsync(SoapNote note, CancellationToken cancellationToken = default)
    {
        _context.SoapNotes.Update(note);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddSoapAmendmentAsync(SoapNoteAmendment amendment, CancellationToken cancellationToken = default)
    {
        _context.SoapNoteAmendments.Add(amendment);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Prescription?> GetPrescriptionByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Prescriptions.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<(List<Prescription> Items, int TotalCount)> GetPrescriptionsPagedAsync(
        int page,
        int pageSize,
        int? patientId,
        string? status,
        string? search,
        int? prescribedByUserId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Prescriptions.AsNoTracking().AsQueryable();

        if (prescribedByUserId.HasValue)
        {
            query = query.Where(p => p.PrescribedByUserId == prescribedByUserId.Value);
        }
        if (patientId.HasValue)
        {
            query = query.Where(p => p.PatientId == patientId.Value);
        }
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<PrescriptionStatus>(status, true, out var parsed))
        {
            query = query.Where(p => p.Status == parsed);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(p =>
                p.PrescriptionCode.ToLower().Contains(term) ||
                p.PatientName.ToLower().Contains(term) ||
                p.MedicationName.ToLower().Contains(term) ||
                p.PharmacyName.ToLower().Contains(term));
        }

        var ordered = query.OrderByDescending(p => p.PrescribedAtUtc);
        var total = await ordered.CountAsync(cancellationToken);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task<string> GenerateNextPrescriptionCodeAsync(CancellationToken cancellationToken = default)
    {
        var prefix = $"RX-{DateTime.UtcNow.Year}-";
        var latest = await _context.Prescriptions
            .AsNoTracking()
            .Where(p => p.PrescriptionCode.StartsWith(prefix))
            .OrderByDescending(p => p.Id)
            .Select(p => p.PrescriptionCode)
            .FirstOrDefaultAsync(cancellationToken);

        var seq = 1;
        if (!string.IsNullOrWhiteSpace(latest) && int.TryParse(latest[prefix.Length..], out var parsed))
        {
            seq = parsed + 1;
        }
        return $"{prefix}{seq:D4}";
    }

    public async Task AddPrescriptionAsync(Prescription prescription, CancellationToken cancellationToken = default)
    {
        _context.Prescriptions.Add(prescription);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdatePrescriptionAsync(Prescription prescription, CancellationToken cancellationToken = default)
    {
        _context.Prescriptions.Update(prescription);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<ClinicalMetricsDto> GetMetricsAsync(int? providerUserId = null, CancellationToken cancellationToken = default)
    {
        var encountersQuery = _context.Encounters.AsNoTracking().AsQueryable();
        var soapQuery = _context.SoapNotes.AsNoTracking().AsQueryable();
        var rxQuery = _context.Prescriptions.AsNoTracking().AsQueryable();

        if (providerUserId.HasValue)
        {
            encountersQuery = encountersQuery.Where(e => e.ProviderUserId == providerUserId.Value);
            soapQuery = soapQuery.Where(s => s.Encounter.ProviderUserId == providerUserId.Value);
            rxQuery = rxQuery.Where(p => p.PrescribedByUserId == providerUserId.Value);
        }

        return new ClinicalMetricsDto
        {
            TotalEncounters = await encountersQuery.CountAsync(cancellationToken),
            OpenEncounters = await encountersQuery.CountAsync(e => e.Status != EncounterStatus.Completed, cancellationToken),
            RoomedEncounters = await encountersQuery.CountAsync(e => e.Status == EncounterStatus.Roomed, cancellationToken),
            SignedSoapNotes = await soapQuery.CountAsync(s => s.Status == SoapNoteStatus.Signed, cancellationToken),
            PendingSignatureNotes = await soapQuery.CountAsync(s => s.Status == SoapNoteStatus.Draft, cancellationToken),
            TotalPrescriptions = await rxQuery.CountAsync(cancellationToken),
            ActivePrescriptions = await rxQuery.CountAsync(p => p.Status != PrescriptionStatus.Cancelled, cancellationToken)
        };
    }
}
