using System.ComponentModel.DataAnnotations;
using CareBridge.PatientService.Domain.Enums;

namespace CareBridge.PatientService.Application.DTOs;

public class CreatePatientDto
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100, MinimumLength = 2)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100, MinimumLength = 2)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Date of birth is required.")]
    public DateOnly DateOfBirth { get; set; }

    [Required(ErrorMessage = "Gender is required.")]
    [EnumDataType(typeof(Gender))]
    public Gender Gender { get; set; }

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone]
    [StringLength(20, MinimumLength = 7)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "City is required.")]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "State is required.")]
    [StringLength(100)]
    public string State { get; set; } = string.Empty;

    [Required(ErrorMessage = "Postal code is required.")]
    [StringLength(20, MinimumLength = 3)]
    public string PostalCode { get; set; } = string.Empty;

    [StringLength(10)]
    public string? BloodGroup { get; set; }

    [Required(ErrorMessage = "Emergency contact name is required.")]
    [StringLength(150, MinimumLength = 2)]
    public string EmergencyContactName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Emergency contact number is required.")]
    [Phone]
    [StringLength(20, MinimumLength = 7)]
    public string EmergencyContactNumber { get; set; } = string.Empty;

    public PatientStatus Status { get; set; } = PatientStatus.Active;
}

public class UpdatePatientDto : CreatePatientDto
{
}

public class UpdateMyPatientProfileDto
{
    [Required]
    [Phone]
    [StringLength(20, MinimumLength = 7)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string State { get; set; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 3)]
    public string PostalCode { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string EmergencyContactName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(20, MinimumLength = 7)]
    public string EmergencyContactNumber { get; set; } = string.Empty;
}

public class UpdatePatientStatusDto
{
    [Required]
    [EnumDataType(typeof(PatientStatus))]
    public PatientStatus Status { get; set; }
}

public class LinkPatientUserDto
{
    public int? UserId { get; set; }
}

public class PatientResponseDto
{
    public int Id { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public DateOnly DateOfBirth { get; set; }
    public int Age { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string? BloodGroup { get; set; }
    public string EmergencyContactName { get; set; } = string.Empty;
    public string EmergencyContactNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int? UserId { get; set; }
    public string? PrimaryInsuranceProvider { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class PatientSummaryDto
{
    public int Id { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public int Age { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? BloodGroup { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PrimaryInsuranceProvider { get; set; }
}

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

public class FrontDeskDashboardDto
{
    public int TotalRegisteredPatients { get; set; }
    public int TodaysRegistrations { get; set; }
    public int PendingPreAuthorizations { get; set; }
    public int TotalPreAuthorizations { get; set; }
    public List<RecentPatientDto> RecentPatients { get; set; } = new();
    public List<DailyRegistrationStatDto> WeeklyRegistrations { get; set; } = new();
}

public class RecentPatientDto
{
    public int Id { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public int Age { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class DailyRegistrationStatDto
{
    public string DateLabel { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class InternalPatientDto
{
    public int Id { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public int Age { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int? UserId { get; set; }
}

public class EnsureInsuranceRequestDto
{
    [Required]
    [StringLength(150)]
    public string InsuranceProvider { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string PolicyNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string PolicyHolderName { get; set; } = string.Empty;
}

public class InternalInsuranceDto
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public string InsuranceProvider { get; set; } = string.Empty;
    public string PolicyNumber { get; set; } = string.Empty;
    public string PolicyHolderName { get; set; } = string.Empty;
}

public class PatientMetricsDto
{
    public int TotalPatients { get; set; }
    public int ActivePatients { get; set; }
    public int FollowUpPatients { get; set; }
    public int InactivePatients { get; set; }
    public int TodaysRegistrations { get; set; }
}
