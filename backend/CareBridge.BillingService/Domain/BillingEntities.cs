using CareBridge.BillingService.Domain.Enums;
using CareBridge.Shared.Models;

namespace CareBridge.BillingService.Domain.Entities;

public class PreAuthorization : BaseEntity
{
    public string RequestNumber { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public int InsuranceDetailId { get; set; }
    public string RequestedProcedure { get; set; } = string.Empty;
    public string ReasonForRequest { get; set; } = string.Empty;
    public decimal EstimatedCost { get; set; }
    public DateOnly RequestDate { get; set; }
    public PreAuthorizationStatus Status { get; set; } = PreAuthorizationStatus.Pending;
    public string? AdditionalNotes { get; set; }

    public ICollection<PreAuthorizationDocument> Documents { get; set; } = new List<PreAuthorizationDocument>();
}

public class PreAuthorizationDocument : BaseEntity
{
    public int PreAuthorizationId { get; set; }
    public PreAuthorization PreAuthorization { get; set; } = null!;

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
}

public class Claim : BaseEntity
{
    public string ClaimNumber { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public int? EncounterId { get; set; }
    public string PayerName { get; set; } = string.Empty;
    public DateOnly ServiceDate { get; set; }
    public decimal BilledAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Submitted;
    public string? DenialReason { get; set; }
    public int SubmittedByUserId { get; set; }

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public class Payment : BaseEntity
{
    public int ClaimId { get; set; }
    public Claim Claim { get; set; } = null!;

    public decimal Amount { get; set; }
    public DateOnly PaymentDate { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.InsurancePayer;
    public string ReferenceNumber { get; set; } = string.Empty;
    public int RecordedByUserId { get; set; }
}
