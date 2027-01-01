using System.ComponentModel.DataAnnotations;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.DTOs.Employee;

public class CreateEmployeeDto
{
    [Required(ErrorMessage = "Employee code is required.")]
    [StringLength(30, MinimumLength = 2, ErrorMessage = "Employee code must be between 2 and 30 characters.")]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "First name must be between 2 and 100 characters.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Last name must be between 2 and 100 characters.")]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Invalid email address format.")]
    [StringLength(150, ErrorMessage = "Email cannot exceed 150 characters.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Invalid phone number format.")]
    [StringLength(20, MinimumLength = 7, ErrorMessage = "Phone number must be between 7 and 20 characters.")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Designation is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Designation must be between 2 and 100 characters.")]
    public string Designation { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid department.")]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Shift is required.")]
    [EnumDataType(typeof(EmployeeShift), ErrorMessage = "Invalid shift value.")]
    public EmployeeShift Shift { get; set; } = EmployeeShift.Day;

    [Required(ErrorMessage = "Monthly gross salary is required.")]
    [Range(0.01, 10000000, ErrorMessage = "Monthly gross salary must be greater than zero.")]
    public decimal MonthlyGrossSalary { get; set; }

    [Required(ErrorMessage = "Date of joining is required.")]
    public DateOnly DateOfJoining { get; set; }

    [Required(ErrorMessage = "Employment status is required.")]
    [EnumDataType(typeof(EmploymentStatus), ErrorMessage = "Invalid employment status value.")]
    public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Active;

    [Range(1, int.MaxValue, ErrorMessage = "UserId must be a positive integer when provided.")]
    public int? UserId { get; set; }
}
