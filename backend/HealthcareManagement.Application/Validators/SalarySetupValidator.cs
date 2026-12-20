using HealthcareManagement.Application.DTOs.Salary;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Validators;

public static class SalarySetupValidator
{
    public static void ValidateConfiguration(UpdateSalaryConfigurationDto dto)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(dto.ConfigName))
        {
            errors["ConfigName"] = ["Configuration name is required."];
        }

        if (dto.BasicPercent < 0 || dto.BasicPercent > 100)
        {
            errors["BasicPercent"] = ["Basic percentage must be between 0 and 100."];
        }

        if (dto.HraPercent < 0 || dto.HraPercent > 100)
        {
            errors["HraPercent"] = ["HRA percentage must be between 0 and 100."];
        }

        if (dto.BasicPercent + dto.HraPercent > 100)
        {
            errors["HraPercent"] = ["Basic % + HRA % cannot exceed 100% because Special Allowance is the remaining balance."];
        }

        if (dto.OtStartsAfterHours < 1 || dto.OtStartsAfterHours > 24)
        {
            errors["OtStartsAfterHours"] = ["OT threshold hours must be between 1 and 24."];
        }

        if (dto.OtMultiplier < 1 || dto.OtMultiplier > 10)
        {
            errors["OtMultiplier"] = ["OT multiplier must be between 1 and 10."];
        }

        if (dto.NightShiftAllowance < 0)
        {
            errors["NightShiftAllowance"] = ["Night shift allowance cannot be negative."];
        }

        if (dto.PfRatePercent < 0 || dto.PfRatePercent > 100)
        {
            errors["PfRatePercent"] = ["PF rate must be between 0 and 100 percent."];
        }

        if (dto.PfCapAmount < 0)
        {
            errors["PfCapAmount"] = ["PF cap amount cannot be negative."];
        }

        if (dto.EsiRatePercent < 0 || dto.EsiRatePercent > 100)
        {
            errors["EsiRatePercent"] = ["ESI rate must be between 0 and 100 percent."];
        }

        if (dto.EsiGrossLimit < 0)
        {
            errors["EsiGrossLimit"] = ["ESI gross limit cannot be negative."];
        }

        if (dto.ProfessionalTaxAmount < 0)
        {
            errors["ProfessionalTaxAmount"] = ["Professional tax amount cannot be negative."];
        }

        if (dto.ProfessionalTaxMinEarnings < 0)
        {
            errors["ProfessionalTaxMinEarnings"] = ["Professional tax minimum earnings cannot be negative."];
        }

        if (dto.TdsStandardDeduction < 0)
        {
            errors["TdsStandardDeduction"] = ["TDS standard deduction cannot be negative."];
        }

        if (dto.TdsCessPercent < 0 || dto.TdsCessPercent > 100)
        {
            errors["TdsCessPercent"] = ["TDS cess percentage must be between 0 and 100."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Salary configuration validation failed.", errors);
        }
    }

    public static void ValidateComponent(
        string name,
        SalaryComponentType componentType,
        SalaryCalculationMode calculationMode,
        decimal value)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length < 2)
        {
            errors["Name"] = ["Component name must be at least 2 characters."];
        }

        if (!Enum.IsDefined(typeof(SalaryComponentType), componentType))
        {
            errors["ComponentType"] = ["Component type must be Earning or Deduction."];
        }

        if (!Enum.IsDefined(typeof(SalaryCalculationMode), calculationMode))
        {
            errors["CalculationMode"] = ["Calculation mode must be Fixed or PercentOfGross."];
        }

        if (value <= 0)
        {
            errors["Value"] = ["Component value must be greater than zero."];
        }
        else if (calculationMode == SalaryCalculationMode.PercentOfGross && value > 100)
        {
            errors["Value"] = ["Percentage value cannot exceed 100% when using PercentOfGross mode."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Salary component validation failed.", errors);
        }
    }
}
