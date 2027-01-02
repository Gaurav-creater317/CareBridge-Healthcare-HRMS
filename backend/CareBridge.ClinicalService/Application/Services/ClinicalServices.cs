using CareBridge.ClinicalService.Application.DTOs;
using CareBridge.ClinicalService.Application.Interfaces;
using CareBridge.ClinicalService.Domain.Entities;
using CareBridge.ClinicalService.Domain.Enums;
using CareBridge.Shared.Exceptions;
using CareBridge.Shared.Models;

namespace CareBridge.ClinicalService.Application.Services;

public class EncounterAppService : IEncounterAppService
{
    private readonly IClinicalRepository _repo;
    private readonly IPatientInternalClient _patientClient;
    private readonly IIdentityInternalClient _identityClient;
    private readonly IAppointmentInternalClient _appointmentClient;

    public EncounterAppService(
        IClinicalRepository repo,
        IPatientInternalClient patientClient,
        IIdentityInternalClient identityClient,
        IAppointmentInternalClient appointmentClient)
    {
        _repo = repo;
        _patientClient = patientClient;
        _identityClient = identityClient;
        _appointmentClient = appointmentClient;
    }

    public async Task<PagedResultDto<EncounterResponseDto>> GetEncountersAsync(
        int page = 1,
        int pageSize = 20,
        string? status = null,
        int? patientId = null,
        int? providerUserId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 50);
        var (items, totalCount) = await _repo.GetEncountersPagedAsync(safePage, safeSize, status, patientId, providerUserId, search, cancellationToken);

        return new PagedResultDto<EncounterResponseDto>
        {
            Items = items.Select(ClinicalMapper.ToEncounterDto).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safeSize
        };
    }

    public async Task<EncounterResponseDto> GetByIdAsync(int id, int? doctorScopeUserId = null, CancellationToken cancellationToken = default)
    {
        var encounter = await _repo.GetEncounterByIdAsync(id, includeDetails: true, cancellationToken)
            ?? throw new NotFoundException($"Encounter with ID {id} was not found.");

        if (doctorScopeUserId.HasValue && encounter.ProviderUserId != doctorScopeUserId.Value)
        {
            throw new ForbiddenException("You can only access your own clinical encounters.");
        }

        return ClinicalMapper.ToEncounterDto(encounter);
    }

    public async Task<EncounterResponseDto> CreateAsync(CreateEncounterDto dto, CancellationToken cancellationToken = default)
    {
        var patient = await _patientClient.GetPatientByIdAsync(dto.PatientId, cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {dto.PatientId} was not found.");

        if (dto.AppointmentId.HasValue)
        {
            var appointment = await _appointmentClient.GetAppointmentByIdAsync(dto.AppointmentId.Value, cancellationToken)
                ?? throw new NotFoundException($"Appointment with ID {dto.AppointmentId.Value} was not found.");

            if (appointment.PatientId != patient.Id)
            {
                throw new ValidationException("Selected appointment belongs to a different patient.");
            }
        }

        var provider = await _identityClient.GetUserByIdAsync(dto.ProviderUserId, cancellationToken)
            ?? throw new NotFoundException($"Provider user with ID {dto.ProviderUserId} was not found.");

        if (!provider.IsActive || !provider.Role.Equals("Doctor", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Assigned encounter provider must be an active Doctor.");
        }

        var code = await _repo.GenerateNextEncounterCodeAsync(cancellationToken);
        var entity = new Encounter
        {
            EncounterCode = code,
            PatientId = patient.Id,
            PatientCode = patient.PatientCode,
            PatientName = patient.FullName,
            AppointmentId = dto.AppointmentId,
            ProviderUserId = provider.Id,
            ProviderName = provider.FullName,
            VisitType = dto.VisitType.Trim(),
            EncounterDate = dto.EncounterDate,
            Status = EncounterStatus.Open,
            ChiefComplaint = string.IsNullOrWhiteSpace(dto.ChiefComplaint) ? null : dto.ChiefComplaint.Trim()
        };

        await _repo.AddEncounterAsync(entity, cancellationToken);
        return ClinicalMapper.ToEncounterDto(entity);
    }

    public async Task<EncounterResponseDto> UpdateStatusAsync(int id, EncounterStatus status, int? doctorScopeUserId = null, CancellationToken cancellationToken = default)
    {
        var encounter = await _repo.GetEncounterByIdAsync(id, includeDetails: true, cancellationToken)
            ?? throw new NotFoundException($"Encounter with ID {id} was not found.");

        if (doctorScopeUserId.HasValue && encounter.ProviderUserId != doctorScopeUserId.Value)
        {
            throw new ForbiddenException("You can only update your own clinical encounters.");
        }

        encounter.Status = status;
        await _repo.UpdateEncounterAsync(encounter, cancellationToken);
        return ClinicalMapper.ToEncounterDto(encounter);
    }
}

public class VitalAppService : IVitalAppService
{
    private readonly IClinicalRepository _repo;

    public VitalAppService(IClinicalRepository repo)
    {
        _repo = repo;
    }

    public async Task<List<VitalResponseDto>> GetByEncounterAsync(int encounterId, int? doctorScopeUserId = null, CancellationToken cancellationToken = default)
    {
        var encounter = await _repo.GetEncounterByIdAsync(encounterId, cancellationToken: cancellationToken)
            ?? throw new NotFoundException($"Encounter with ID {encounterId} was not found.");

        if (doctorScopeUserId.HasValue && encounter.ProviderUserId != doctorScopeUserId.Value)
        {
            throw new ForbiddenException("You can only view vitals for your own clinical encounters.");
        }

        var vitals = await _repo.GetVitalsByEncounterAsync(encounter.Id, cancellationToken);
        return vitals.Select(ClinicalMapper.ToVitalDto).ToList();
    }

    public async Task<VitalResponseDto> RecordVitalAsync(
        RecordVitalDto dto,
        int userId,
        string fullName,
        int? doctorScopeUserId = null,
        CancellationToken cancellationToken = default)
    {
        var encounter = await _repo.GetEncounterByIdAsync(dto.EncounterId, cancellationToken: cancellationToken)
            ?? throw new NotFoundException($"Encounter with ID {dto.EncounterId} was not found.");

        if (doctorScopeUserId.HasValue && encounter.ProviderUserId != doctorScopeUserId.Value)
        {
            throw new ForbiddenException("You can only record vitals for your own clinical encounters.");
        }

        var vital = new Vital
        {
            EncounterId = encounter.Id,
            BloodPressure = dto.BloodPressure.Trim(),
            HeartRate = dto.HeartRate,
            TemperatureF = dto.TemperatureF,
            RespiratoryRate = dto.RespiratoryRate,
            Spo2Percent = dto.Spo2Percent,
            HeightCm = dto.HeightCm,
            WeightKg = dto.WeightKg,
            RecordedByUserId = userId,
            RecordedByName = fullName,
            RecordedAtUtc = DateTime.UtcNow
        };

        await _repo.AddVitalAsync(vital, cancellationToken);

        if (encounter.Status == EncounterStatus.Open)
        {
            encounter.Status = EncounterStatus.Roomed;
            await _repo.UpdateEncounterAsync(encounter, cancellationToken);
        }

        return ClinicalMapper.ToVitalDto(vital);
    }
}

public class SoapNoteAppService : ISoapNoteAppService
{
    private readonly IClinicalRepository _repo;
    private readonly IPatientInternalClient _patientClient;

    public SoapNoteAppService(IClinicalRepository repo, IPatientInternalClient patientClient)
    {
        _repo = repo;
        _patientClient = patientClient;
    }

    public async Task<PagedResultDto<SoapNoteResponseDto>> GetAllAsync(
        int page = 1,
        int pageSize = 20,
        string? status = null,
        string? search = null,
        int? providerUserId = null,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 50);
        var (items, totalCount) = await _repo.GetSoapNotesPagedAsync(safePage, safeSize, status, search, providerUserId, cancellationToken);

        return new PagedResultDto<SoapNoteResponseDto>
        {
            Items = items.Select(ClinicalMapper.ToSoapDto).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safeSize
        };
    }

    public async Task<SoapNoteResponseDto?> GetByEncounterAsync(int encounterId, int? doctorScopeUserId = null, CancellationToken cancellationToken = default)
    {
        if (doctorScopeUserId.HasValue)
        {
            var encounter = await _repo.GetEncounterByIdAsync(encounterId, cancellationToken: cancellationToken)
                ?? throw new NotFoundException($"Encounter with ID {encounterId} was not found.");

            if (encounter.ProviderUserId != doctorScopeUserId.Value)
            {
                throw new ForbiddenException("You can only view SOAP notes for your own clinical encounters.");
            }
        }

        var note = await _repo.GetSoapNoteByEncounterIdAsync(encounterId, cancellationToken);
        return note is null ? null : ClinicalMapper.ToSoapDto(note);
    }

    public async Task<SoapNoteResponseDto> GetByIdAsync(int id, int? doctorScopeUserId = null, CancellationToken cancellationToken = default)
    {
        var note = await _repo.GetSoapNoteByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"SOAP Note with ID {id} was not found.");

        if (doctorScopeUserId.HasValue && note.Encounter?.ProviderUserId != doctorScopeUserId.Value)
        {
            throw new ForbiddenException("You can only view SOAP notes for your own clinical encounters.");
        }

        return ClinicalMapper.ToSoapDto(note);
    }

    public async Task<SoapNoteResponseDto> SaveDraftAsync(SaveSoapDraftDto dto, int? doctorScopeUserId = null, CancellationToken cancellationToken = default)
    {
        var encounter = await _repo.GetEncounterByIdAsync(dto.EncounterId, includeDetails: true, cancellationToken)
            ?? throw new NotFoundException($"Encounter with ID {dto.EncounterId} was not found.");

        if (doctorScopeUserId.HasValue && encounter.ProviderUserId != doctorScopeUserId.Value)
        {
            throw new ForbiddenException("You can only draft SOAP notes for your own clinical encounters.");
        }

        var existing = await _repo.GetSoapNoteByEncounterIdAsync(encounter.Id, cancellationToken);
        if (existing is not null)
        {
            if (existing.IsLocked || existing.Status == SoapNoteStatus.Signed)
            {
                throw new ConflictException("Signed SOAP notes are locked and cannot be edited. Add an amendment instead.");
            }

            existing.Subjective = dto.Subjective.Trim();
            existing.Objective = dto.Objective.Trim();
            existing.Assessment = dto.Assessment.Trim();
            existing.Plan = dto.Plan.Trim();
            existing.AllergiesReviewed = dto.AllergiesReviewed.Trim();
            existing.MedicationReconciliation = dto.MedicationReconciliation.Trim();
            existing.FollowUpTimeframe = string.IsNullOrWhiteSpace(dto.FollowUpTimeframe) ? null : dto.FollowUpTimeframe.Trim();
            existing.VisitDisposition = string.IsNullOrWhiteSpace(dto.VisitDisposition) ? null : dto.VisitDisposition.Trim();

            await _repo.UpdateSoapNoteAsync(existing, cancellationToken);

            var reloaded = await _repo.GetSoapNoteByIdAsync(existing.Id, cancellationToken)!;
            return ClinicalMapper.ToSoapDto(reloaded!);
        }

        var note = new SoapNote
        {
            EncounterId = encounter.Id,
            Subjective = dto.Subjective.Trim(),
            Objective = dto.Objective.Trim(),
            Assessment = dto.Assessment.Trim(),
            Plan = dto.Plan.Trim(),
            AllergiesReviewed = dto.AllergiesReviewed.Trim(),
            MedicationReconciliation = dto.MedicationReconciliation.Trim(),
            FollowUpTimeframe = string.IsNullOrWhiteSpace(dto.FollowUpTimeframe) ? null : dto.FollowUpTimeframe.Trim(),
            VisitDisposition = string.IsNullOrWhiteSpace(dto.VisitDisposition) ? null : dto.VisitDisposition.Trim(),
            Status = SoapNoteStatus.Draft,
            IsLocked = false
        };

        await _repo.AddSoapNoteAsync(note, cancellationToken);

        if (encounter.Status is EncounterStatus.Open or EncounterStatus.Roomed)
        {
            encounter.Status = EncounterStatus.InProgress;
            await _repo.UpdateEncounterAsync(encounter, cancellationToken);
        }

        var created = await _repo.GetSoapNoteByIdAsync(note.Id, cancellationToken);
        return ClinicalMapper.ToSoapDto(created!);
    }

    public async Task<SoapNoteResponseDto> SignAsync(int id, int doctorUserId, string doctorName, CancellationToken cancellationToken = default)
    {
        var note = await _repo.GetSoapNoteByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"SOAP Note with ID {id} was not found.");

        if (note.Encounter is not null && note.Encounter.ProviderUserId != doctorUserId)
        {
            throw new ForbiddenException("You can only sign SOAP notes for your own clinical encounters.");
        }

        if (note.IsLocked || note.Status == SoapNoteStatus.Signed)
        {
            throw new ConflictException("This SOAP note is already signed and locked.");
        }

        if (string.IsNullOrWhiteSpace(note.Subjective) ||
            string.IsNullOrWhiteSpace(note.Objective) ||
            string.IsNullOrWhiteSpace(note.Assessment) ||
            string.IsNullOrWhiteSpace(note.Plan))
        {
            throw new ValidationException("All four SOAP sections (Subjective, Objective, Assessment, Plan) must be completed before signing.");
        }

        note.Status = SoapNoteStatus.Signed;
        note.IsLocked = true;
        note.SignedByUserId = doctorUserId;
        note.SignedByName = doctorName;
        note.SignedAtUtc = DateTime.UtcNow;

        await _repo.UpdateSoapNoteAsync(note, cancellationToken);

        if (note.Encounter is not null && note.Encounter.Status != EncounterStatus.Completed)
        {
            note.Encounter.Status = EncounterStatus.Completed;
            await _repo.UpdateEncounterAsync(note.Encounter, cancellationToken);
        }

        return ClinicalMapper.ToSoapDto(note);
    }

    public async Task<SoapNoteResponseDto> AddAmendmentAsync(
        int id,
        CreateSoapAmendmentDto dto,
        int doctorUserId,
        string doctorName,
        CancellationToken cancellationToken = default)
    {
        var note = await _repo.GetSoapNoteByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"SOAP Note with ID {id} was not found.");

        if (note.Encounter is not null && note.Encounter.ProviderUserId != doctorUserId)
        {
            throw new ForbiddenException("You can only amend SOAP notes for your own clinical encounters.");
        }

        if (note.Status != SoapNoteStatus.Signed || !note.IsLocked)
        {
            throw new ConflictException("Amendments can only be added after a SOAP note has been signed and locked.");
        }

        var amendment = new SoapNoteAmendment
        {
            SoapNoteId = note.Id,
            Reason = dto.Reason.Trim(),
            AmendmentText = dto.AmendmentText.Trim(),
            AmendedByUserId = doctorUserId,
            AmendedByName = doctorName,
            AmendedAtUtc = DateTime.UtcNow
        };

        await _repo.AddSoapAmendmentAsync(amendment, cancellationToken);
        var updated = await _repo.GetSoapNoteByIdAsync(note.Id, cancellationToken);
        return ClinicalMapper.ToSoapDto(updated!);
    }

    public async Task<List<PatientVisitSummaryDto>> GetMySignedVisitSummariesAsync(
        int patientUserId,
        CancellationToken cancellationToken = default)
    {
        var patient = await _patientClient.GetPatientByUserIdAsync(patientUserId, cancellationToken)
            ?? throw new NotFoundException("No patient profile is linked to your account.");

        var signedEncounters = await _repo.GetSignedEncountersForPatientAsync(patient.Id, cancellationToken);

        return signedEncounters
            .Where(e => e.SoapNote is not null && e.SoapNote.Status == SoapNoteStatus.Signed && e.SoapNote.IsLocked)
            .Select(e =>
            {
                var note = e.SoapNote!;
                var latestVital = e.Vitals.OrderByDescending(v => v.RecordedAtUtc).FirstOrDefault();
                return new PatientVisitSummaryDto
                {
                    EncounterId = e.Id,
                    EncounterCode = e.EncounterCode,
                    VisitDate = e.EncounterDate,
                    VisitType = e.VisitType,
                    ProviderName = e.ProviderName,
                    SignedAtUtc = note.SignedAtUtc ?? note.UpdatedAt,
                    SignedByName = note.SignedByName ?? e.ProviderName,
                    AssessmentSummary = note.Assessment,
                    PlanInstructions = note.Plan,
                    FollowUpTimeframe = note.FollowUpTimeframe,
                    VisitDisposition = note.VisitDisposition,
                    VitalsSummary = latestVital is null ? null : ClinicalMapper.ToVitalDto(latestVital),
                    Prescriptions = e.Prescriptions.Select(ClinicalMapper.ToPrescriptionDto).ToList(),
                    Amendments = note.Amendments.Select(ClinicalMapper.ToAmendmentDto).ToList()
                };
            })
            .ToList();
    }
}

public class PrescriptionAppService : IPrescriptionAppService
{
    private readonly IClinicalRepository _repo;
    private readonly IPatientInternalClient _patientClient;

    public PrescriptionAppService(IClinicalRepository repo, IPatientInternalClient patientClient)
    {
        _repo = repo;
        _patientClient = patientClient;
    }

    public async Task<PagedResultDto<PrescriptionResponseDto>> GetAllAsync(
        int page = 1,
        int pageSize = 20,
        int? patientId = null,
        string? status = null,
        string? search = null,
        int? prescribedByUserId = null,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 50);
        var (items, totalCount) = await _repo.GetPrescriptionsPagedAsync(safePage, safeSize, patientId, status, search, prescribedByUserId, cancellationToken);

        return new PagedResultDto<PrescriptionResponseDto>
        {
            Items = items.Select(ClinicalMapper.ToPrescriptionDto).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safeSize
        };
    }

    public async Task<PagedResultDto<PrescriptionResponseDto>> GetMyPrescriptionsAsync(
        int patientUserId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var patient = await _patientClient.GetPatientByUserIdAsync(patientUserId, cancellationToken)
            ?? throw new NotFoundException("No patient profile is linked to your account.");

        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 50);
        var (items, totalCount) = await _repo.GetPrescriptionsPagedAsync(safePage, safeSize, patient.Id, null, null, null, cancellationToken);

        return new PagedResultDto<PrescriptionResponseDto>
        {
            Items = items.Select(ClinicalMapper.ToPrescriptionDto).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safeSize
        };
    }

    public async Task<PrescriptionResponseDto> CreateAsync(
        CreatePrescriptionDto dto,
        int doctorUserId,
        string doctorName,
        CancellationToken cancellationToken = default)
    {
        var patient = await _patientClient.GetPatientByIdAsync(dto.PatientId, cancellationToken)
            ?? throw new NotFoundException($"Patient with ID {dto.PatientId} was not found.");

        if (dto.EncounterId.HasValue)
        {
            var encounter = await _repo.GetEncounterByIdAsync(dto.EncounterId.Value, cancellationToken: cancellationToken)
                ?? throw new NotFoundException($"Encounter with ID {dto.EncounterId.Value} was not found.");

            if (encounter.PatientId != patient.Id)
            {
                throw new ValidationException("Selected encounter does not belong to the selected patient.");
            }

            if (encounter.ProviderUserId != doctorUserId)
            {
                throw new ForbiddenException("You can only prescribe under your own clinical encounters.");
            }
        }

        var code = await _repo.GenerateNextPrescriptionCodeAsync(cancellationToken);
        var rx = new Prescription
        {
            PrescriptionCode = code,
            PatientId = patient.Id,
            PatientCode = patient.PatientCode,
            PatientName = patient.FullName,
            EncounterId = dto.EncounterId,
            MedicationName = dto.MedicationName.Trim(),
            Dosage = dto.Dosage.Trim(),
            Directions = dto.Directions.Trim(),
            Frequency = dto.Frequency.Trim(),
            Duration = dto.Duration.Trim(),
            PharmacyName = dto.PharmacyName.Trim(),
            Status = PrescriptionStatus.Sent,
            PrescribedByUserId = doctorUserId,
            PrescribedByName = doctorName,
            PrescribedAtUtc = DateTime.UtcNow
        };

        await _repo.AddPrescriptionAsync(rx, cancellationToken);
        return ClinicalMapper.ToPrescriptionDto(rx);
    }

    public async Task<PrescriptionResponseDto> UpdateStatusAsync(int id, PrescriptionStatus status, int? doctorScopeUserId = null, CancellationToken cancellationToken = default)
    {
        var rx = await _repo.GetPrescriptionByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Prescription with ID {id} was not found.");

        if (doctorScopeUserId.HasValue && rx.PrescribedByUserId != doctorScopeUserId.Value)
        {
            throw new ForbiddenException("You can only update prescriptions that you issued.");
        }

        rx.Status = status;
        await _repo.UpdatePrescriptionAsync(rx, cancellationToken);
        return ClinicalMapper.ToPrescriptionDto(rx);
    }
}

internal static class ClinicalMapper
{
    public static EncounterResponseDto ToEncounterDto(Encounter e)
    {
        var latestVital = e.Vitals.OrderByDescending(v => v.RecordedAtUtc).FirstOrDefault();
        return new EncounterResponseDto
        {
            Id = e.Id,
            EncounterCode = e.EncounterCode,
            PatientId = e.PatientId,
            PatientCode = e.PatientCode,
            PatientName = e.PatientName,
            AppointmentId = e.AppointmentId,
            ProviderUserId = e.ProviderUserId,
            ProviderName = e.ProviderName,
            VisitType = e.VisitType,
            EncounterDate = e.EncounterDate,
            Status = e.Status.ToString(),
            ChiefComplaint = e.ChiefComplaint,
            SoapStatus = e.SoapNote is null ? "None" : e.SoapNote.Status.ToString(),
            SoapNoteId = e.SoapNote?.Id,
            LatestVitals = latestVital is null ? null : ToVitalDto(latestVital),
            CreatedAt = e.CreatedAt
        };
    }

    public static VitalResponseDto ToVitalDto(Vital v) => new()
    {
        Id = v.Id,
        EncounterId = v.EncounterId,
        BloodPressure = v.BloodPressure,
        HeartRate = v.HeartRate,
        TemperatureF = v.TemperatureF,
        RespiratoryRate = v.RespiratoryRate,
        Spo2Percent = v.Spo2Percent,
        HeightCm = v.HeightCm,
        WeightKg = v.WeightKg,
        RecordedByUserId = v.RecordedByUserId,
        RecordedByName = v.RecordedByName,
        RecordedAtUtc = v.RecordedAtUtc
    };

    public static SoapAmendmentResponseDto ToAmendmentDto(SoapNoteAmendment a) => new()
    {
        Id = a.Id,
        Reason = a.Reason,
        AmendmentText = a.AmendmentText,
        AmendedByUserId = a.AmendedByUserId,
        AmendedByName = a.AmendedByName,
        AmendedAtUtc = a.AmendedAtUtc
    };

    public static SoapNoteResponseDto ToSoapDto(SoapNote s)
    {
        var latestVital = s.Encounter?.Vitals.OrderByDescending(v => v.RecordedAtUtc).FirstOrDefault();
        return new SoapNoteResponseDto
        {
            Id = s.Id,
            EncounterId = s.EncounterId,
            EncounterCode = s.Encounter?.EncounterCode ?? string.Empty,
            PatientId = s.Encounter?.PatientId ?? 0,
            PatientCode = s.Encounter?.PatientCode ?? string.Empty,
            PatientName = s.Encounter?.PatientName ?? string.Empty,
            ProviderName = s.Encounter?.ProviderName ?? string.Empty,
            EncounterDate = s.Encounter?.EncounterDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            VisitType = s.Encounter?.VisitType ?? string.Empty,
            Subjective = s.Subjective,
            Objective = s.Objective,
            Assessment = s.Assessment,
            Plan = s.Plan,
            AllergiesReviewed = s.AllergiesReviewed,
            MedicationReconciliation = s.MedicationReconciliation,
            FollowUpTimeframe = s.FollowUpTimeframe,
            VisitDisposition = s.VisitDisposition,
            Status = s.Status.ToString(),
            IsLocked = s.IsLocked,
            SignedByUserId = s.SignedByUserId,
            SignedByName = s.SignedByName,
            SignedAtUtc = s.SignedAtUtc,
            LatestVitals = latestVital is null ? null : ToVitalDto(latestVital),
            Amendments = s.Amendments.OrderByDescending(a => a.AmendedAtUtc).Select(ToAmendmentDto).ToList(),
            UpdatedAt = s.UpdatedAt
        };
    }

    public static PrescriptionResponseDto ToPrescriptionDto(Prescription p) => new()
    {
        Id = p.Id,
        PrescriptionCode = p.PrescriptionCode,
        PatientId = p.PatientId,
        PatientCode = p.PatientCode,
        PatientName = p.PatientName,
        EncounterId = p.EncounterId,
        MedicationName = p.MedicationName,
        Dosage = p.Dosage,
        Directions = p.Directions,
        Frequency = p.Frequency,
        Duration = p.Duration,
        PharmacyName = p.PharmacyName,
        Status = p.Status.ToString(),
        PrescribedByUserId = p.PrescribedByUserId,
        PrescribedByName = p.PrescribedByName,
        PrescribedAtUtc = p.PrescribedAtUtc
    };
}
