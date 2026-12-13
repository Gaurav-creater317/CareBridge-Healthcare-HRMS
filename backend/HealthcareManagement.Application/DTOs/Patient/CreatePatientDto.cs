using System.ComponentModel.DataAnnotations;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.DTOs.Patient;

public class CreatePatientDto
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "First name must be between 2 and 100 characters.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Last name must be between 2 and 100 characters.")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Date of birth is required.")]
    public DateOnly DateOfBirth { get; set; }

    [Required(ErrorMessage = "Gender is required.")]
    [EnumDataType(typeof(Gender), ErrorMessage = "Invalid gender value.")]
    public Gender Gender { get; set; }

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Invalid phone number format.")]
    [StringLength(20, MinimumLength = 7, ErrorMessage = "Phone number must be between 7 and 20 characters.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Invalid email address format.")]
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
    [StringLength(20, MinimumLength = 3, ErrorMessage = "Postal code must be between 3 and 20 characters.")]
    public string PostalCode { get; set; } = string.Empty;

    [StringLength(10)]
    public string? BloodGroup { get; set; }

    [Required(ErrorMessage = "Emergency contact name is required.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Emergency contact name must be at least 2 characters.")]
    public string EmergencyContactName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Emergency contact number is required.")]
    [Phone(ErrorMessage = "Invalid emergency contact number format.")]
    [StringLength(20, MinimumLength = 7, ErrorMessage = "Emergency contact number must be between 7 and 20 characters.")]
    public string EmergencyContactNumber { get; set; } = string.Empty;
}
