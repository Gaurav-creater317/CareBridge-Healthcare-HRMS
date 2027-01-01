using System.ComponentModel.DataAnnotations;

namespace CareBridge.HrmsService.Application.DTOs.Dashboard;

public class HrmsDashboardSummaryDto
{
    public DateOnly BusinessDate { get; set; }
    public bool IsHolidayToday { get; set; }
    public string? HolidayName { get; set; }
    public bool IsWeeklyOffToday { get; set; }
    public DateTime GeneratedAtUtc { get; set; }

    public HrmsEmployeeSummaryDto EmployeeSummary { get; set; } = new();
    public HrmsTodayAttendanceDto TodayAttendanceSummary { get; set; } = new();
    public List<HrmsDepartmentAttendanceDto> DepartmentAttendanceSummary { get; set; } = new();
    public HrmsPendingLeaveSummaryDto PendingLeaveSummary { get; set; } = new();
    public HrmsLatestPayrollDto? LatestPayrollSummary { get; set; }
    public List<HrmsAttentionAlertDto> AttentionAlerts { get; set; } = new();
}

public class HrmsEmployeeSummaryDto
{
    public int TotalEmployees { get; set; }
    public int ActiveEmployees { get; set; }
    public int InactiveEmployees { get; set; }
}

public class HrmsTodayAttendanceDto
{
    public int Present { get; set; }
    public int HalfDay { get; set; }
    public int LateArrivals { get; set; }
    public int Absent { get; set; }
    public int OnLeave { get; set; }
    public int NotMarked { get; set; }
}

public class HrmsDepartmentAttendanceDto
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int TotalEmployees { get; set; }
    public int Present { get; set; }
    public int HalfDay { get; set; }
    public int Absent { get; set; }
    public int OnLeave { get; set; }
    public int NotMarked { get; set; }
}

public class HrmsPendingLeaveSummaryDto
{
    public int TotalPending { get; set; }
    public List<HrmsRecentPendingLeaveDto> RecentRequests { get; set; } = new();
}

public class HrmsRecentPendingLeaveDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string LeaveType { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public DateTime AppliedDate { get; set; }
}

public class HrmsLatestPayrollDto
{
    public int Id { get; set; }
    public string PayrollMonth { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TotalEmployees { get; set; }
    public decimal GrossPayroll { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class HrmsAttentionAlertDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = "Info";
    public string NavigationTarget { get; set; } = "/hrms/dashboard";
}

public class HrmsAiInsightsRequestDto
{
    public DateOnly? Date { get; set; }

    [StringLength(300, ErrorMessage = "Question cannot exceed 300 characters.")]
    public string? Question { get; set; }
}

public class HrmsAiInsightsResponseDto
{
    public DateOnly BusinessDate { get; set; }
    public string? QuestionAsked { get; set; }
    public string OverallStatus { get; set; } = "Healthy";
    public string Summary { get; set; } = string.Empty;
    public List<string> Highlights { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
    public string ProviderModel { get; set; } = string.Empty;
    public bool IsFallbackMode { get; set; }
    public DateTime GeneratedAtUtc { get; set; }
}
