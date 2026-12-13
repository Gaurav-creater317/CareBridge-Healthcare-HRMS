using HealthcareManagement.Domain.Common;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Domain.Entities;

public class PayrollRun : BaseEntity
{
    // Format: YYYY-MM (e.g., 2026-11)
    public string PayrollMonth { get; set; } = string.Empty;
    public PayrollStatus Status { get; set; } = PayrollStatus.Draft;

    public decimal TotalGrossEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalNetPay { get; set; }
    public decimal TotalLopAmount { get; set; }

    public DateTime? LockedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? DisbursedAt { get; set; }

    public int? ProcessedByUserId { get; set; }
    public User? ProcessedByUser { get; set; }

    public ICollection<Payslip> Payslips { get; set; } = new List<Payslip>();
}
