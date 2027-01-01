using System.Text.Json;
using CareBridge.HrmsService.Application.DTOs.Payroll;
using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.Services;

public static class PayrollCalculator
{
    public static Payslip BuildPayslip(
        Employee employee,
        int year,
        int month,
        IReadOnlyCollection<AttendanceRecord> employeeRecords,
        SalaryConfiguration config,
        IReadOnlyCollection<SalaryComponent> activeComponents)
    {
        var totalDays = DateTime.DaysInMonth(year, month);

        var presentDays = employeeRecords.Count(r => r.Status == AttendanceStatus.Present);
        var halfDays = employeeRecords.Count(r => r.Status == AttendanceStatus.HalfDay);
        var absentDays = employeeRecords.Count(r => r.Status == AttendanceStatus.Absent);
        var lateDays = employeeRecords.Count(r => r.IsLate);

        var lopDays = Round2(absentDays + (halfDays * 0.5m));
        var paidDays = Math.Max(0m, Round2(totalDays - lopDays));
        var proRateFactor = totalDays > 0 ? paidDays / totalDays : 0m;

        var overtimeHours = Round2(employeeRecords
            .Where(r => r.Status == AttendanceStatus.Present)
            .Sum(r => Math.Max(0m, r.WorkedHours - config.OtStartsAfterHours)));

        var nightShifts = employee.Shift == EmployeeShift.Night
            ? employeeRecords.Count(r => r.Status == AttendanceStatus.Present)
            : 0;

        var specialAllowancePercent = 100m - config.BasicPercent - config.HraPercent;
        var basicAmount = Round2(employee.MonthlyGrossSalary * (config.BasicPercent / 100m) * proRateFactor);
        var hraAmount = Round2(employee.MonthlyGrossSalary * (config.HraPercent / 100m) * proRateFactor);
        var specialAllowanceAmount = Round2(employee.MonthlyGrossSalary * (specialAllowancePercent / 100m) * proRateFactor);

        var lopAmount = Math.Max(0m, Round2(employee.MonthlyGrossSalary - (basicAmount + hraAmount + specialAllowanceAmount)));

        var hourlyBaseRate = totalDays > 0 && config.OtStartsAfterHours > 0
            ? employee.MonthlyGrossSalary / totalDays / config.OtStartsAfterHours
            : 0m;
        var overtimeAmount = Round2(overtimeHours * hourlyBaseRate * config.OtMultiplier);
        var nightAllowanceAmount = Round2(nightShifts * config.NightShiftAllowance);

        var customEarnings = new List<PayrollLineItemDto>();
        var customDeductions = new List<PayrollLineItemDto>();

        foreach (var comp in activeComponents.Where(c => c.IsActive))
        {
            var calculated = comp.CalculationMode == SalaryCalculationMode.PercentOfGross
                ? Round2(employee.MonthlyGrossSalary * (comp.Value / 100m) * proRateFactor)
                : Round2(comp.Value);

            var lineItem = new PayrollLineItemDto
            {
                Name = comp.Name,
                Amount = calculated
            };

            if (comp.ComponentType == SalaryComponentType.Earning)
            {
                customEarnings.Add(lineItem);
            }
            else
            {
                customDeductions.Add(lineItem);
            }
        }

        var customEarningsAmount = Round2(customEarnings.Sum(x => x.Amount));
        var customDeductionsAmount = Round2(customDeductions.Sum(x => x.Amount));

        var grossEarnings = Round2(
            basicAmount +
            hraAmount +
            specialAllowanceAmount +
            overtimeAmount +
            nightAllowanceAmount +
            customEarningsAmount);

        var pfAmount = config.PfEnabled
            ? Math.Min(Round2(basicAmount * (config.PfRatePercent / 100m)), config.PfCapAmount)
            : 0m;

        var esiAmount = config.EsiEnabled && employee.MonthlyGrossSalary <= config.EsiGrossLimit
            ? Round2(grossEarnings * (config.EsiRatePercent / 100m))
            : 0m;

        var professionalTaxAmount = config.ProfessionalTaxEnabled && grossEarnings > config.ProfessionalTaxMinEarnings
            ? Round2(config.ProfessionalTaxAmount)
            : 0m;

        var tdsAmount = 0m;
        if (config.TdsEnabled)
        {
            var taxableAnnual = Math.Max(0m, (grossEarnings - pfAmount - professionalTaxAmount) * 12m - config.TdsStandardDeduction);
            var annualTax = CalculateAnnualTax(taxableAnnual, config.TdsCessPercent);
            tdsAmount = Round2(annualTax / 12m);
        }

        var totalDeductions = Round2(
            pfAmount +
            esiAmount +
            professionalTaxAmount +
            tdsAmount +
            customDeductionsAmount);

        var netPay = Round2(grossEarnings - totalDeductions);

        string? attentionFlag = null;
        if (lopDays >= 3m)
        {
            attentionFlag = "High LOP";
        }
        else if (lateDays >= 4)
        {
            attentionFlag = "Frequent late";
        }

        return new Payslip
        {
            EmployeeId = employee.Id,
            TotalDays = totalDays,
            PaidDays = paidDays,
            LopDays = lopDays,
            OvertimeHours = overtimeHours,
            NightShifts = nightShifts,
            BasicAmount = basicAmount,
            HraAmount = hraAmount,
            SpecialAllowanceAmount = specialAllowanceAmount,
            OvertimeAmount = overtimeAmount,
            NightAllowanceAmount = nightAllowanceAmount,
            CustomEarningsAmount = customEarningsAmount,
            CustomEarningsJson = JsonSerializer.Serialize(customEarnings),
            GrossEarnings = grossEarnings,
            PfAmount = pfAmount,
            EsiAmount = esiAmount,
            ProfessionalTaxAmount = professionalTaxAmount,
            TdsAmount = tdsAmount,
            CustomDeductionsAmount = customDeductionsAmount,
            CustomDeductionsJson = JsonSerializer.Serialize(customDeductions),
            TotalDeductions = totalDeductions,
            NetPay = netPay,
            LopAmount = lopAmount,
            AttentionFlag = attentionFlag
        };
    }

    private static decimal CalculateAnnualTax(decimal taxableIncome, decimal cessPercent)
    {
        var slabs = new (decimal Limit, decimal Rate)[]
        {
            (300000m, 0m),
            (700000m, 0.05m),
            (1000000m, 0.10m),
            (1200000m, 0.15m),
            (1500000m, 0.20m),
            (decimal.MaxValue, 0.30m)
        };

        decimal tax = 0m;
        decimal previousLimit = 0m;

        foreach (var (limit, rate) in slabs)
        {
            if (taxableIncome > previousLimit)
            {
                tax += (Math.Min(taxableIncome, limit) - previousLimit) * rate;
            }
            previousLimit = limit;
        }

        return tax * (1m + cessPercent / 100m);
    }

    private static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
