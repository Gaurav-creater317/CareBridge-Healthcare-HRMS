namespace HealthcareManagement.Application.DTOs.PreAuthorization;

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
