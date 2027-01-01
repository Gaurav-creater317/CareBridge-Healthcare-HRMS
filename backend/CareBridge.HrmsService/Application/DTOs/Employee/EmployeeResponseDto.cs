namespace CareBridge.HrmsService.Application.DTOs.Employee;

public class EmployeeResponseDto
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string? Email { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string Shift { get; set; } = string.Empty;
    public decimal MonthlyGrossSalary { get; set; }
    public DateOnly DateOfJoining { get; set; }
    public string EmploymentStatus { get; set; } = string.Empty;
    public int? UserId { get; set; }
    public bool HasLoginAccount => UserId.HasValue;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
