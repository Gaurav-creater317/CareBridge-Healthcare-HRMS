namespace HealthcareManagement.Application.DTOs.Patient;

public class AiExtractResponseDto
{
    public bool IsFallbackMode { get; set; }
    public string ExtractionMethod { get; set; } = string.Empty;
    public string Notice { get; set; } = string.Empty;
    public string? SourceFileName { get; set; }
    public string? AgentSummary { get; set; }

    public List<string> AgentSteps { get; set; } = new();
    public List<string> MissingFields { get; set; } = new();
    public bool IsPotentialDuplicate { get; set; }
    public string? DuplicateWarning { get; set; }

    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? BloodGroup { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactNumber { get; set; }
}
