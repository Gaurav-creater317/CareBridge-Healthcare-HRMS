using System.ComponentModel.DataAnnotations;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.DTOs.Leave;

public class LeaveListResponseDto
{
    public int TotalRequests { get; set; }
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int RejectedCount { get; set; }
    public List<LeaveRequestDto> Items { get; set; } = new();
}

public class LeaveRequestDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string LeaveType { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public int LeaveDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int? ReviewedByUserId { get; set; }
    public string? ReviewedByName { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewerNotes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateLeaveRequestDto
{
    [Required(ErrorMessage = "Employee selection is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid employee.")]
    public int EmployeeId { get; set; }

    [Required(ErrorMessage = "Leave type is required.")]
    [EnumDataType(typeof(LeaveType), ErrorMessage = "Invalid leave type.")]
    public LeaveType LeaveType { get; set; }

    [Required(ErrorMessage = "Start date is required.")]
    public DateOnly FromDate { get; set; }

    [Required(ErrorMessage = "End date is required.")]
    public DateOnly ToDate { get; set; }

    [Required(ErrorMessage = "Reason is required.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Reason must be between 5 and 500 characters.")]
    public string Reason { get; set; } = string.Empty;
}

public class ApproveLeaveRequestDto
{
    [StringLength(500, ErrorMessage = "Reviewer notes cannot exceed 500 characters.")]
    public string? ReviewerNotes { get; set; }
}

public class RejectLeaveRequestDto
{
    [Required(ErrorMessage = "Rejection reason is required.")]
    [StringLength(500, MinimumLength = 3, ErrorMessage = "Rejection reason must be between 3 and 500 characters.")]
    public string ReviewerNotes { get; set; } = string.Empty;
}

public class LeaveApprovalResultDto
{
    public LeaveRequestDto LeaveRequest { get; set; } = null!;
    public int AttendanceDaysMarked { get; set; }
    public int AttendanceDaysPreserved { get; set; }
    public List<DateOnly> PreservedDates { get; set; } = new();
    public string Message { get; set; } = string.Empty;
}
