using CareBridge.Shared.Models;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Domain.Entities;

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
