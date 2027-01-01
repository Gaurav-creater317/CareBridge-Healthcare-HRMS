using System.ComponentModel.DataAnnotations;
using CareBridge.ClinicalService.Domain.Enums;

namespace CareBridge.ClinicalService.Application.DTOs;

public class CreateEncounterDto
{
    [Required]
    public int PatientId { get; set; }

    public int? AppointmentId { get; set; }

    [Required]
    public int ProviderUserId { get; set; }

    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string VisitType { get; set; } = "Office visit";

    [Required]
    public DateOnly EncounterDate { get; set; }

    [StringLength(500)]
    public string? ChiefComplaint { get; set; }
}

public class UpdateEncounterStatusDto
{
    [Required]
    [EnumDataType(typeof(EncounterStatus))]
    public EncounterStatus Status { get; set; }
}

public class EncounterResponseDto
{
    public int Id { get; set; }
    public string EncounterCode { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public int? AppointmentId { get; set; }
    public int ProviderUserId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string VisitType { get; set; } = string.Empty;
    public DateOnly EncounterDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ChiefComplaint { get; set; }
    public string SoapStatus { get; set; } = "None";
    public int? SoapNoteId { get; set; }
    public VitalResponseDto? LatestVitals { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class RecordVitalDto
{
    [Required]
    public int EncounterId { get; set; }

    [Required]
    [StringLength(20)]
    public string BloodPressure { get; set; } = string.Empty;

    [Range(25, 250)]
    public int HeartRate { get; set; }

    [Range(90, 112)]
    public decimal TemperatureF { get; set; }

    [Range(6, 60)]
    public int RespiratoryRate { get; set; }

    [Range(50, 100)]
    public int Spo2Percent { get; set; }

    [Range(30, 260)]
    public decimal? HeightCm { get; set; }

    [Range(1, 450)]
    public decimal? WeightKg { get; set; }
}

public class VitalResponseDto
{
    public int Id { get; set; }
    public int EncounterId { get; set; }
    public string BloodPressure { get; set; } = string.Empty;
    public int HeartRate { get; set; }
    public decimal TemperatureF { get; set; }
    public int RespiratoryRate { get; set; }
    public int Spo2Percent { get; set; }
    public decimal? HeightCm { get; set; }
    public decimal? WeightKg { get; set; }
    public int RecordedByUserId { get; set; }
    public string RecordedByName { get; set; } = string.Empty;
    public DateTime RecordedAtUtc { get; set; }
}

public class SaveSoapDraftDto
{
    [Required]
    public int EncounterId { get; set; }

    [StringLength(4000)]
    public string Subjective { get; set; } = string.Empty;

    [StringLength(4000)]
    public string Objective { get; set; } = string.Empty;

    [StringLength(4000)]
    public string Assessment { get; set; } = string.Empty;

    [StringLength(4000)]
    public string Plan { get; set; } = string.Empty;

    [StringLength(60)]
    public string AllergiesReviewed { get; set; } = "Not documented";

    [StringLength(60)]
    public string MedicationReconciliation { get; set; } = "Not documented";

    [StringLength(100)]
    public string? FollowUpTimeframe { get; set; }

    [StringLength(100)]
    public string? VisitDisposition { get; set; }
}

public class CreateSoapAmendmentDto
{
    [Required(ErrorMessage = "Amendment reason is required.")]
    [StringLength(250, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;

    [Required(ErrorMessage = "Amendment details are required.")]
    [StringLength(2000, MinimumLength = 5)]
    public string AmendmentText { get; set; } = string.Empty;
}

public class SoapAmendmentResponseDto
{
    public int Id { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string AmendmentText { get; set; } = string.Empty;
    public int AmendedByUserId { get; set; }
    public string AmendedByName { get; set; } = string.Empty;
    public DateTime AmendedAtUtc { get; set; }
}

public class SoapNoteResponseDto
{
    public int Id { get; set; }
    public int EncounterId { get; set; }
    public string EncounterCode { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public DateOnly EncounterDate { get; set; }
    public string VisitType { get; set; } = string.Empty;
    public string Subjective { get; set; } = string.Empty;
    public string Objective { get; set; } = string.Empty;
    public string Assessment { get; set; } = string.Empty;
    public string Plan { get; set; } = string.Empty;
    public string AllergiesReviewed { get; set; } = string.Empty;
    public string MedicationReconciliation { get; set; } = string.Empty;
    public string? FollowUpTimeframe { get; set; }
    public string? VisitDisposition { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsLocked { get; set; }
    public int? SignedByUserId { get; set; }
    public string? SignedByName { get; set; }
    public DateTime? SignedAtUtc { get; set; }
    public VitalResponseDto? LatestVitals { get; set; }
    public List<SoapAmendmentResponseDto> Amendments { get; set; } = new();
    public DateTime UpdatedAt { get; set; }
}

public class PatientVisitSummaryDto
{
    public int EncounterId { get; set; }
    public string EncounterCode { get; set; } = string.Empty;
    public DateOnly VisitDate { get; set; }
    public string VisitType { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public DateTime SignedAtUtc { get; set; }
    public string SignedByName { get; set; } = string.Empty;
    public string AssessmentSummary { get; set; } = string.Empty;
    public string PlanInstructions { get; set; } = string.Empty;
    public string? FollowUpTimeframe { get; set; }
    public string? VisitDisposition { get; set; }
    public VitalResponseDto? VitalsSummary { get; set; }
    public List<PrescriptionResponseDto> Prescriptions { get; set; } = new();
    public List<SoapAmendmentResponseDto> Amendments { get; set; } = new();
}

public class CreatePrescriptionDto
{
    [Required]
    public int PatientId { get; set; }

    public int? EncounterId { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string MedicationName { get; set; } = string.Empty;

    [Required]
    [StringLength(80, MinimumLength = 1)]
    public string Dosage { get; set; } = string.Empty;

    [Required]
    [StringLength(250, MinimumLength = 2)]
    public string Directions { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Frequency { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Duration { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string PharmacyName { get; set; } = "CVS Pharmacy";
}

public class UpdatePrescriptionStatusDto
{
    [Required]
    [EnumDataType(typeof(PrescriptionStatus))]
    public PrescriptionStatus Status { get; set; }
}

public class PrescriptionResponseDto
{
    public int Id { get; set; }
    public string PrescriptionCode { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public int? EncounterId { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public string Directions { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string PharmacyName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int PrescribedByUserId { get; set; }
    public string PrescribedByName { get; set; } = string.Empty;
    public DateTime PrescribedAtUtc { get; set; }
}

public class ClinicalMetricsDto
{
    public int TotalEncounters { get; set; }
    public int OpenEncounters { get; set; }
    public int RoomedEncounters { get; set; }
    public int SignedSoapNotes { get; set; }
    public int PendingSignatureNotes { get; set; }
    public int TotalPrescriptions { get; set; }
    public int ActivePrescriptions { get; set; }
}
