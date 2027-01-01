using System.ComponentModel.DataAnnotations;
using CareBridge.BillingService.Domain.Enums;

namespace CareBridge.BillingService.Application.DTOs;

public class CreatePreAuthorizationDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int PatientId { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string InsuranceProvider { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string InsurancePolicyNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string PolicyHolderName { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string RequestedProcedure { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 5)]
    public string ReasonForRequest { get; set; } = string.Empty;

    [Required]
    [Range(typeof(decimal), "0.01", "10000000")]
    public decimal EstimatedCost { get; set; }

    [Required]
    public DateOnly RequestDate { get; set; }

    [StringLength(1000)]
    public string? AdditionalNotes { get; set; }
}

public class PreAuthDecisionDto
{
    [StringLength(500)]
    public string? Notes { get; set; }
}

public class PreAuthorizationDocumentDto
{
    public int Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PreAuthorizationResponseDto
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public string InsuranceProvider { get; set; } = string.Empty;
    public string InsurancePolicyNumber { get; set; } = string.Empty;
    public string PolicyHolderName { get; set; } = string.Empty;
    public string RequestedProcedure { get; set; } = string.Empty;
    public string ReasonForRequest { get; set; } = string.Empty;
    public decimal EstimatedCost { get; set; }
    public DateOnly RequestDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? AdditionalNotes { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<PreAuthorizationDocumentDto> Documents { get; set; } = new();
}

public class CreateClaimDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int PatientId { get; set; }

    public int? EncounterId { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string PayerName { get; set; } = string.Empty;

    [Required]
    public DateOnly ServiceDate { get; set; }

    [Required]
    [Range(typeof(decimal), "0.01", "10000000")]
    public decimal BilledAmount { get; set; }
}

public class RecordPaymentDto
{
    [Required]
    [Range(typeof(decimal), "0.01", "10000000")]
    public decimal Amount { get; set; }

    [Required]
    public DateOnly PaymentDate { get; set; }

    [Required]
    [EnumDataType(typeof(PaymentMethod))]
    public PaymentMethod Method { get; set; } = PaymentMethod.InsurancePayer;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string ReferenceNumber { get; set; } = string.Empty;
}

public class DenyClaimDto
{
    [Required(ErrorMessage = "Denial reason is required.")]
    [StringLength(400, MinimumLength = 3)]
    public string DenialReason { get; set; } = string.Empty;
}

public class PaymentResponseDto
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly PaymentDate { get; set; }
    public string Method { get; set; } = string.Empty;
    public string ReferenceNumber { get; set; } = string.Empty;
    public int RecordedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ClaimResponseDto
{
    public int Id { get; set; }
    public string ClaimNumber { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public int? EncounterId { get; set; }
    public string PayerName { get; set; } = string.Empty;
    public DateOnly ServiceDate { get; set; }
    public decimal BilledAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceAmount => Math.Max(0m, BilledAmount - PaidAmount);
    public string Status { get; set; } = string.Empty;
    public string? DenialReason { get; set; }
    public int SubmittedByUserId { get; set; }
    public List<PaymentResponseDto> Payments { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class BillingSummaryDto
{
    public int SubmittedCount { get; set; }
    public decimal SubmittedAmount { get; set; }
    public int PaidCount { get; set; }
    public decimal PaidAmount { get; set; }
    public int DeniedCount { get; set; }
    public decimal DeniedAmount { get; set; }
    public int InProcessCount { get; set; }
    public decimal InProcessAmount { get; set; }
    public int PendingPreAuthorizations { get; set; }
    public int TotalPreAuthorizations { get; set; }
    public decimal OutstandingBalance { get; set; }
}

public class PreAuthCountsDto
{
    public int PendingCount { get; set; }
    public int TotalCount { get; set; }
}
