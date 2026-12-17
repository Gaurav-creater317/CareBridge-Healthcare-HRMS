using System.ComponentModel.DataAnnotations;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.DTOs.Employee;

public class UpdateEmployeeStatusDto
{
    [Required(ErrorMessage = "Employment status is required.")]
    [EnumDataType(typeof(EmploymentStatus), ErrorMessage = "Invalid employment status value.")]
    public EmploymentStatus EmploymentStatus { get; set; }
}
