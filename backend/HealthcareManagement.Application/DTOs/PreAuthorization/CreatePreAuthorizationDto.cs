using System.ComponentModel.DataAnnotations;

namespace HealthcareManagement.Application.DTOs.PreAuthorization;

public class CreatePreAuthorizationDto
{
    [Required(ErrorMessage = "Patient selection is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid patient.")]
    public int PatientId { get; set; }

    [Required(ErrorMessage = "Insurance provider is required.")]
    [StringLength(150, MinimumLength = 2)]
    public string InsuranceProvider { get; set; } = string.Empty;

    [Required(ErrorMessage = "Insurance policy number is required.")]
    [StringLength(100, MinimumLength = 3)]
    public string InsurancePolicyNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Policy holder name is required.")]
    [StringLength(150, MinimumLength = 2)]
    public string PolicyHolderName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Requested procedure or service is required.")]
    [StringLength(250, MinimumLength = 3)]
    public string RequestedProcedure { get; set; } = string.Empty;

    [Required(ErrorMessage = "Reason for request is required.")]
    [StringLength(1000, MinimumLength = 5)]
    public string ReasonForRequest { get; set; } = string.Empty;

    [Required(ErrorMessage = "Estimated cost is required.")]
    [Range(0.01, 10000000, ErrorMessage = "Estimated cost must be greater than zero.")]
    public decimal EstimatedCost { get; set; }

    [Required(ErrorMessage = "Request date is required.")]
    public DateOnly RequestDate { get; set; }

    [StringLength(1000)]
    public string? AdditionalNotes { get; set; }
}
