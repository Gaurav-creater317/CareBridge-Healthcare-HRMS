using CareBridge.Shared.Models;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Domain.Entities;

public class SalaryComponent : BaseEntity
{
    public int SalaryConfigurationId { get; set; }
    public SalaryConfiguration SalaryConfiguration { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public SalaryComponentType ComponentType { get; set; }
    public SalaryCalculationMode CalculationMode { get; set; }
    public decimal Value { get; set; }
    public bool IsActive { get; set; } = true;
}
