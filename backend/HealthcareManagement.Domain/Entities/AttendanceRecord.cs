using HealthcareManagement.Domain.Common;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Domain.Entities;

public class AttendanceRecord : BaseEntity
{
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public DateOnly Date { get; set; }
    public AttendanceStatus Status { get; set; }
    public TimeOnly? CheckInTime { get; set; }
    public TimeOnly? CheckOutTime { get; set; }
    public decimal WorkedHours { get; set; }
    public bool IsLate { get; set; }
    public bool IsManualOverride { get; set; }
    public string? Remarks { get; set; }
}
