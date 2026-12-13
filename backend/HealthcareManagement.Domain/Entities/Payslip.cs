using HealthcareManagement.Domain.Common;

namespace HealthcareManagement.Domain.Entities;

public class Payslip : BaseEntity
{
    public int PayrollRunId { get; set; }
    public PayrollRun PayrollRun { get; set; } = null!;

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public int TotalDays { get; set; }
    public decimal PaidDays { get; set; }
    public decimal LopDays { get; set; }
    public decimal OvertimeHours { get; set; }
    public int NightShifts { get; set; }

    public decimal BasicAmount { get; set; }
    public decimal HraAmount { get; set; }
    public decimal SpecialAllowanceAmount { get; set; }
    public decimal OvertimeAmount { get; set; }
    public decimal NightAllowanceAmount { get; set; }
    public decimal CustomEarningsAmount { get; set; }
    public string? CustomEarningsJson { get; set; }
    public decimal GrossEarnings { get; set; }

    public decimal PfAmount { get; set; }
    public decimal EsiAmount { get; set; }
    public decimal ProfessionalTaxAmount { get; set; }
    public decimal TdsAmount { get; set; }
    public decimal CustomDeductionsAmount { get; set; }
    public string? CustomDeductionsJson { get; set; }
    public decimal TotalDeductions { get; set; }

    public decimal NetPay { get; set; }
    public decimal LopAmount { get; set; }
    public string? AttentionFlag { get; set; }
}
