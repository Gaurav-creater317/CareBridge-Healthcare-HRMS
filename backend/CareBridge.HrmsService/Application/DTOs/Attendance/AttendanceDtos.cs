using System.ComponentModel.DataAnnotations;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.DTOs.Attendance;

public class AttendanceOverviewResponseDto
{
    public DateOnly Date { get; set; }
    public int TotalActiveEmployees { get; set; }
    public int PresentCount { get; set; }
    public int AbsentCount { get; set; }
    public int HalfDayCount { get; set; }
    public int PaidLeaveCount { get; set; }
    public int NotMarkedCount { get; set; }
    public List<DailyAttendanceItemDto> Items { get; set; } = new();
}

public class DailyAttendanceItemDto
{
    public int? AttendanceId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string Shift { get; set; } = string.Empty;
    public string EmploymentStatus { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public TimeOnly? CheckInTime { get; set; }
    public TimeOnly? CheckOutTime { get; set; }
    public decimal WorkedHours { get; set; }
    public string Status { get; set; } = "NotMarked";
    public bool IsLate { get; set; }
    public bool IsManualOverride { get; set; }
    public string? Remarks { get; set; }
}

public class AttendanceRecordDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string Shift { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public string Status { get; set; } = string.Empty;
    public TimeOnly? CheckInTime { get; set; }
    public TimeOnly? CheckOutTime { get; set; }
    public decimal WorkedHours { get; set; }
    public bool IsLate { get; set; }
    public bool IsManualOverride { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class MarkAttendanceDto
{
    [Required(ErrorMessage = "Employee selection is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid employee.")]
    public int EmployeeId { get; set; }

    [Required(ErrorMessage = "Attendance date is required.")]
    public DateOnly Date { get; set; }

    [Required(ErrorMessage = "Attendance status is required.")]
    [EnumDataType(typeof(AttendanceStatus), ErrorMessage = "Invalid attendance status.")]
    public AttendanceStatus Status { get; set; }

    public TimeOnly? CheckInTime { get; set; }
    public TimeOnly? CheckOutTime { get; set; }

    [StringLength(250, ErrorMessage = "Remarks cannot exceed 250 characters.")]
    public string? Remarks { get; set; }
}

public class UpdateAttendanceDto
{
    [Required(ErrorMessage = "Attendance status is required.")]
    [EnumDataType(typeof(AttendanceStatus), ErrorMessage = "Invalid attendance status.")]
    public AttendanceStatus Status { get; set; }

    public TimeOnly? CheckInTime { get; set; }
    public TimeOnly? CheckOutTime { get; set; }

    [StringLength(250, ErrorMessage = "Remarks cannot exceed 250 characters.")]
    public string? Remarks { get; set; }
}

public class CheckInDto
{
    [Required(ErrorMessage = "Employee selection is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid employee.")]
    public int EmployeeId { get; set; }

    [Required(ErrorMessage = "Attendance date is required.")]
    public DateOnly Date { get; set; }

    [Required(ErrorMessage = "Check-in time is required.")]
    public TimeOnly CheckInTime { get; set; }

    [StringLength(250, ErrorMessage = "Remarks cannot exceed 250 characters.")]
    public string? Remarks { get; set; }
}

public class CheckOutDto
{
    [Required(ErrorMessage = "Employee selection is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid employee.")]
    public int EmployeeId { get; set; }

    [Required(ErrorMessage = "Attendance date is required.")]
    public DateOnly Date { get; set; }

    [Required(ErrorMessage = "Check-out time is required.")]
    public TimeOnly CheckOutTime { get; set; }

    [StringLength(250, ErrorMessage = "Remarks cannot exceed 250 characters.")]
    public string? Remarks { get; set; }
}

public class MonthlyAttendanceSummaryDto
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string Shift { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public int DaysInMonth { get; set; }
    public int TotalPresentDays { get; set; }
    public int TotalAbsentDays { get; set; }
    public int TotalHalfDays { get; set; }
    public int TotalPaidLeaveDays { get; set; }
    public int TotalLateDays { get; set; }
    public decimal TotalWorkedHours { get; set; }
    public List<MonthlyAttendanceDayDto> Days { get; set; } = new();
}

public class MonthlyAttendanceDayDto
{
    public DateOnly Date { get; set; }
    public string DayOfWeek { get; set; } = string.Empty;
    public string DisplayStatus { get; set; } = "NotMarked";
    public bool IsWeekend { get; set; }
    public bool IsHoliday { get; set; }
    public string? HolidayName { get; set; }
    public TimeOnly? CheckInTime { get; set; }
    public TimeOnly? CheckOutTime { get; set; }
    public decimal WorkedHours { get; set; }
    public bool IsLate { get; set; }
    public bool IsManualOverride { get; set; }
}

public class AttendanceCsvImportResultDto
{
    public int TotalRowsProcessed { get; set; }
    public int ImportedCount { get; set; }
    public List<string> Errors { get; set; } = new();
}
