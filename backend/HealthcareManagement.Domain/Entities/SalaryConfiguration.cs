using HealthcareManagement.Domain.Common;

namespace HealthcareManagement.Domain.Entities;

public class SalaryConfiguration : BaseEntity
{
    public string ConfigName { get; set; } = "Default";
    public bool IsActive { get; set; } = true;

    // Earnings structure (% of monthly gross)
    public decimal BasicPercent { get; set; } = 50m;
    public decimal HraPercent { get; set; } = 20m;

    // Overtime and night shift allowances
    public decimal OtStartsAfterHours { get; set; } = 9m;
    public decimal OtMultiplier { get; set; } = 2m;
    public decimal NightShiftAllowance { get; set; } = 300m;

    // Provident Fund (PF)
    public bool PfEnabled { get; set; } = true;
    public decimal PfRatePercent { get; set; } = 12m;
    public decimal PfCapAmount { get; set; } = 1800m;

    // Employee State Insurance (ESI)
    public bool EsiEnabled { get; set; } = true;
    public decimal EsiRatePercent { get; set; } = 0.75m;
    public decimal EsiGrossLimit { get; set; } = 21000m;

    // Professional Tax (PT)
    public bool ProfessionalTaxEnabled { get; set; } = true;
    public decimal ProfessionalTaxAmount { get; set; } = 200m;
    public decimal ProfessionalTaxMinEarnings { get; set; } = 15000m;

    // Income Tax (TDS)
    public bool TdsEnabled { get; set; } = true;
    public decimal TdsStandardDeduction { get; set; } = 75000m;
    public decimal TdsCessPercent { get; set; } = 4m;

    public ICollection<SalaryComponent> Components { get; set; } = new List<SalaryComponent>();
}
