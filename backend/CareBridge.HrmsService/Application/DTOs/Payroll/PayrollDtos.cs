using System.ComponentModel.DataAnnotations;

namespace CareBridge.HrmsService.Application.DTOs.Payroll;

public class GeneratePayrollDto
{
    [Required(ErrorMessage = "Year is required.")]
    [Range(2000, 2100, ErrorMessage = "Year must be between 2000 and 2100.")]
    public int Year { get; set; }

    [Required(ErrorMessage = "Month is required.")]
    [Range(1, 12, ErrorMessage = "Month must be between 1 and 12.")]
    public int Month { get; set; }
}

public class PayrollLineItemDto
{
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class PayrollRunDto
{
    public int Id { get; set; }
    public string PayrollMonth { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TotalEmployees { get; set; }
    public decimal TotalGrossEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalNetPay { get; set; }
    public decimal TotalLopAmount { get; set; }
    public DateTime? LockedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? DisbursedAt { get; set; }
    public int? ProcessedByUserId { get; set; }
    public string? ProcessedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class PayslipDto
{
    public int Id { get; set; }
    public int PayrollRunId { get; set; }
    public string PayrollMonth { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public string PayrollStatus { get; set; } = string.Empty;

    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Shift { get; set; } = string.Empty;

    public int TotalDays { get; set; }
    public decimal PaidDays { get; set; }
    public decimal LopDays { get; set; }
    public decimal OvertimeHours { get; set; }
    public int NightShifts { get; set; }

    public int PresentDays { get; set; }
    public int HalfDays { get; set; }
    public int AbsentDays { get; set; }
    public int PaidLeaveDays { get; set; }

    public decimal BasicAmount { get; set; }
    public decimal HraAmount { get; set; }
    public decimal SpecialAllowanceAmount { get; set; }
    public decimal OvertimeAmount { get; set; }
    public decimal NightAllowanceAmount { get; set; }
    public decimal CustomEarningsAmount { get; set; }
    public List<PayrollLineItemDto> CustomEarnings { get; set; } = new();
    public decimal GrossEarnings { get; set; }

    public decimal PfAmount { get; set; }
    public decimal EsiAmount { get; set; }
    public decimal ProfessionalTaxAmount { get; set; }
    public decimal TdsAmount { get; set; }
    public decimal CustomDeductionsAmount { get; set; }
    public List<PayrollLineItemDto> CustomDeductions { get; set; } = new();
    public decimal TotalDeductions { get; set; }

    public decimal NetPay { get; set; }
    public decimal LopAmount { get; set; }
    public string? AttentionFlag { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class PayrollRunDetailDto
{
    public PayrollRunDto Summary { get; set; } = null!;
    public List<PayslipDto> Payslips { get; set; } = new();
}
