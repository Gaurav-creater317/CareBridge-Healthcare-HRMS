using HealthcareManagement.Domain.Common;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Domain.Entities;

public class PreAuthorization : BaseEntity
{
    public string RequestNumber { get; set; } = string.Empty;

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int InsuranceDetailId { get; set; }
    public InsuranceDetail InsuranceDetail { get; set; } = null!;

    public string RequestedProcedure { get; set; } = string.Empty;
    public string ReasonForRequest { get; set; } = string.Empty;
    public decimal EstimatedCost { get; set; }
    public DateOnly RequestDate { get; set; }
    public PreAuthorizationStatus Status { get; set; } = PreAuthorizationStatus.Pending;
    public string? AdditionalNotes { get; set; }

    public ICollection<PreAuthorizationDocument> Documents { get; set; } = new List<PreAuthorizationDocument>();
}
