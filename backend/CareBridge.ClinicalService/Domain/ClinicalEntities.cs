using CareBridge.ClinicalService.Domain.Enums;
using CareBridge.Shared.Models;

namespace CareBridge.ClinicalService.Domain.Entities;

public class Encounter : BaseEntity
{
    public string EncounterCode { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public int? AppointmentId { get; set; }
    public int ProviderUserId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string VisitType { get; set; } = "Office visit";
    public DateOnly EncounterDate { get; set; }
    public EncounterStatus Status { get; set; } = EncounterStatus.Open;
    public string? ChiefComplaint { get; set; }

    public ICollection<Vital> Vitals { get; set; } = new List<Vital>();
    public SoapNote? SoapNote { get; set; }
    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
}

public class Vital : BaseEntity
{
    public int EncounterId { get; set; }
    public Encounter Encounter { get; set; } = null!;

    public string BloodPressure { get; set; } = string.Empty;
    public int HeartRate { get; set; }
    public decimal TemperatureF { get; set; }
    public int RespiratoryRate { get; set; }
    public int Spo2Percent { get; set; }
    public decimal? HeightCm { get; set; }
    public decimal? WeightKg { get; set; }
    public int RecordedByUserId { get; set; }
    public string RecordedByName { get; set; } = string.Empty;
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
}

public class SoapNote : BaseEntity
{
    public int EncounterId { get; set; }
    public Encounter Encounter { get; set; } = null!;

    public string Subjective { get; set; } = string.Empty;
    public string Objective { get; set; } = string.Empty;
    public string Assessment { get; set; } = string.Empty;
    public string Plan { get; set; } = string.Empty;

    public string AllergiesReviewed { get; set; } = "Not documented";
    public string MedicationReconciliation { get; set; } = "Not documented";
    public string? FollowUpTimeframe { get; set; }
    public string? VisitDisposition { get; set; }

    public SoapNoteStatus Status { get; set; } = SoapNoteStatus.Draft;
    public bool IsLocked { get; set; }
    public int? SignedByUserId { get; set; }
    public string? SignedByName { get; set; }
    public DateTime? SignedAtUtc { get; set; }

    public ICollection<SoapNoteAmendment> Amendments { get; set; } = new List<SoapNoteAmendment>();
}

public class SoapNoteAmendment : BaseEntity
{
    public int SoapNoteId { get; set; }
    public SoapNote SoapNote { get; set; } = null!;

    public string Reason { get; set; } = string.Empty;
    public string AmendmentText { get; set; } = string.Empty;
    public int AmendedByUserId { get; set; }
    public string AmendedByName { get; set; } = string.Empty;
    public DateTime AmendedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Prescription : BaseEntity
{
    public string PrescriptionCode { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public int? EncounterId { get; set; }
    public Encounter? Encounter { get; set; }

    public string MedicationName { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public string Directions { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string PharmacyName { get; set; } = string.Empty;
    public PrescriptionStatus Status { get; set; } = PrescriptionStatus.Sent;
    public int PrescribedByUserId { get; set; }
    public string PrescribedByName { get; set; } = string.Empty;
    public DateTime PrescribedAtUtc { get; set; } = DateTime.UtcNow;
}
