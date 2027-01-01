using System.ComponentModel.DataAnnotations;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.DTOs.Salary;

public class SalaryConfigurationDto
{
    public int Id { get; set; }
    public string ConfigName { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public decimal BasicPercent { get; set; }
    public decimal HraPercent { get; set; }
    public decimal SpecialAllowancePercent { get; set; }

    public decimal OtStartsAfterHours { get; set; }
    public decimal OtMultiplier { get; set; }
    public decimal NightShiftAllowance { get; set; }

    public bool PfEnabled { get; set; }
    public decimal PfRatePercent { get; set; }
    public decimal PfCapAmount { get; set; }

    public bool EsiEnabled { get; set; }
    public decimal EsiRatePercent { get; set; }
    public decimal EsiGrossLimit { get; set; }

    public bool ProfessionalTaxEnabled { get; set; }
    public decimal ProfessionalTaxAmount { get; set; }
    public decimal ProfessionalTaxMinEarnings { get; set; }

    public bool TdsEnabled { get; set; }
    public decimal TdsStandardDeduction { get; set; }
    public decimal TdsCessPercent { get; set; }

    public DateTime UpdatedAt { get; set; }
}

public class UpdateSalaryConfigurationDto
{
    [Required(ErrorMessage = "Configuration name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Configuration name must be between 2 and 100 characters.")]
    public string ConfigName { get; set; } = "Default";

    [Required(ErrorMessage = "Basic percentage is required.")]
    [Range(0, 100, ErrorMessage = "Basic percentage must be between 0 and 100.")]
    public decimal BasicPercent { get; set; }

    [Required(ErrorMessage = "HRA percentage is required.")]
    [Range(0, 100, ErrorMessage = "HRA percentage must be between 0 and 100.")]
    public decimal HraPercent { get; set; }

    [Required(ErrorMessage = "OT threshold hours is required.")]
    [Range(1, 24, ErrorMessage = "OT starts after hours must be between 1 and 24.")]
    public decimal OtStartsAfterHours { get; set; }

    [Required(ErrorMessage = "OT multiplier is required.")]
    [Range(1, 10, ErrorMessage = "OT multiplier must be between 1 and 10.")]
    public decimal OtMultiplier { get; set; }

    [Required(ErrorMessage = "Night shift allowance is required.")]
    [Range(0, 100000, ErrorMessage = "Night shift allowance must be between 0 and 100,000.")]
    public decimal NightShiftAllowance { get; set; }

    public bool PfEnabled { get; set; }

    [Range(0, 100, ErrorMessage = "PF rate must be between 0 and 100 percent.")]
    public decimal PfRatePercent { get; set; }

    [Range(0, 1000000, ErrorMessage = "PF cap amount must be non-negative.")]
    public decimal PfCapAmount { get; set; }

    public bool EsiEnabled { get; set; }

    [Range(0, 100, ErrorMessage = "ESI rate must be between 0 and 100 percent.")]
    public decimal EsiRatePercent { get; set; }

    [Range(0, 10000000, ErrorMessage = "ESI gross limit must be non-negative.")]
    public decimal EsiGrossLimit { get; set; }

    public bool ProfessionalTaxEnabled { get; set; }

    [Range(0, 100000, ErrorMessage = "Professional tax amount must be non-negative.")]
    public decimal ProfessionalTaxAmount { get; set; }

    [Range(0, 10000000, ErrorMessage = "Professional tax minimum earnings must be non-negative.")]
    public decimal ProfessionalTaxMinEarnings { get; set; }

    public bool TdsEnabled { get; set; }

    [Range(0, 10000000, ErrorMessage = "TDS standard deduction must be non-negative.")]
    public decimal TdsStandardDeduction { get; set; }

    [Range(0, 100, ErrorMessage = "TDS cess percentage must be between 0 and 100.")]
    public decimal TdsCessPercent { get; set; }
}

public class SalaryComponentDto
{
    public int Id { get; set; }
    public int SalaryConfigurationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ComponentType { get; set; } = string.Empty;
    public string CalculationMode { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateSalaryComponentDto
{
    [Required(ErrorMessage = "Component name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Component name must be between 2 and 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Component type is required.")]
    [EnumDataType(typeof(SalaryComponentType), ErrorMessage = "Component type must be Earning or Deduction.")]
    public SalaryComponentType ComponentType { get; set; }

    [Required(ErrorMessage = "Calculation mode is required.")]
    [EnumDataType(typeof(SalaryCalculationMode), ErrorMessage = "Calculation mode must be Fixed or PercentOfGross.")]
    public SalaryCalculationMode CalculationMode { get; set; }

    [Required(ErrorMessage = "Component value is required.")]
    [Range(0.01, 10000000, ErrorMessage = "Component value must be greater than zero.")]
    public decimal Value { get; set; }

    public bool IsActive { get; set; } = true;
}

public class UpdateSalaryComponentDto
{
    [Required(ErrorMessage = "Component name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Component name must be between 2 and 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Component type is required.")]
    [EnumDataType(typeof(SalaryComponentType), ErrorMessage = "Component type must be Earning or Deduction.")]
    public SalaryComponentType ComponentType { get; set; }

    [Required(ErrorMessage = "Calculation mode is required.")]
    [EnumDataType(typeof(SalaryCalculationMode), ErrorMessage = "Calculation mode must be Fixed or PercentOfGross.")]
    public SalaryCalculationMode CalculationMode { get; set; }

    [Required(ErrorMessage = "Component value is required.")]
    [Range(0.01, 10000000, ErrorMessage = "Component value must be greater than zero.")]
    public decimal Value { get; set; }

    public bool IsActive { get; set; } = true;
}

public class UpdateSalaryComponentStatusDto
{
    [Required(ErrorMessage = "IsActive status is required.")]
    public bool IsActive { get; set; }
}

public class EmployeeSalaryDto
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Shift { get; set; } = string.Empty;
    public string EmploymentStatus { get; set; } = string.Empty;
    public decimal MonthlyGrossSalary { get; set; }
    public decimal BasicAmount { get; set; }
    public decimal HraAmount { get; set; }
    public decimal SpecialAllowanceAmount { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class UpdateEmployeeSalaryDto
{
    [Required(ErrorMessage = "Monthly gross salary is required.")]
    [Range(0.01, 10000000, ErrorMessage = "Monthly gross salary must be between 0.01 and 10,000,000.")]
    public decimal MonthlyGrossSalary { get; set; }
}
