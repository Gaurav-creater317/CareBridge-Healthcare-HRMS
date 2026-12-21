using System.Globalization;
using System.Text.Json;
using HealthcareManagement.Application.DTOs.Payroll;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Services;

public class PayrollService : IPayrollService
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly ISalarySetupRepository _salaryRepository;
    private readonly IPayslipPdfGenerator _pdfGenerator;

    public PayrollService(
        IPayrollRepository payrollRepository,
        ISalarySetupRepository salaryRepository,
        IPayslipPdfGenerator pdfGenerator)
    {
        _payrollRepository = payrollRepository;
        _salaryRepository = salaryRepository;
        _pdfGenerator = pdfGenerator;
    }

    public async Task<List<PayrollRunDto>> GetPayrollRunsAsync(
        int? year = null,
        int? month = null,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        PayrollStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<PayrollStatus>(status.Trim(), ignoreCase: true, out var statusEnum) ||
                !Enum.IsDefined(typeof(PayrollStatus), statusEnum))
            {
                throw new ValidationException("Invalid payroll status filter. Allowed: Draft, Locked, Approved, Disbursed.");
            }
            parsedStatus = statusEnum;
        }

        var runs = await _payrollRepository.GetAllRunsAsync(cancellationToken);
        IEnumerable<PayrollRun> filtered = runs;

        if (year.HasValue)
        {
            var yearPrefix = $"{year.Value:D4}-";
            filtered = filtered.Where(r => r.PayrollMonth.StartsWith(yearPrefix, StringComparison.Ordinal));
        }

        if (month.HasValue)
        {
            if (month.Value < 1 || month.Value > 12)
            {
                throw new ValidationException("Month filter must be between 1 and 12.");
            }
            var monthSuffix = $"-{month.Value:D2}";
            filtered = filtered.Where(r => r.PayrollMonth.EndsWith(monthSuffix, StringComparison.Ordinal));
        }

        if (parsedStatus.HasValue)
        {
            filtered = filtered.Where(r => r.Status == parsedStatus.Value);
        }

        return filtered.Select(MapRunToDto).ToList();
    }

    public async Task<PayrollRunDetailDto> GetPayrollRunByIdAsync(
        int id,
        string? search = null,
        int? departmentId = null,
        CancellationToken cancellationToken = default)
    {
        var run = await _payrollRepository.GetRunByIdWithPayslipsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Payroll run with ID {id} was not found.");

        var (year, month) = ParsePayrollMonth(run.PayrollMonth);
        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        var attendance = await _payrollRepository.GetAttendanceForMonthAsync(monthStart, monthEnd, cancellationToken);
        var attendanceByEmployee = attendance
            .GroupBy(a => a.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var payslips = FilterPayslips(run.Payslips, search, departmentId)
            .Select(p => MapPayslipToDto(
                p,
                run,
                attendanceByEmployee.TryGetValue(p.EmployeeId, out var empAtt) ? empAtt : []))
            .ToList();

        return new PayrollRunDetailDto
        {
            Summary = MapRunToDto(run),
            Payslips = payslips
        };
    }

    public async Task<PayrollRunDetailDto> GeneratePayrollAsync(
        GeneratePayrollDto dto,
        int processedByUserId,
        CancellationToken cancellationToken = default)
    {
        ValidatePayrollPeriod(dto.Year, dto.Month);

        var payrollMonth = $"{dto.Year:D4}-{dto.Month:D2}";
        var existing = await _payrollRepository.GetRunByMonthAsync(payrollMonth, cancellationToken);
        if (existing is not null)
        {
            throw new ConflictException(
                $"Payroll for {payrollMonth} already exists (Run #{existing.Id}, Status: {existing.Status}).");
        }

        var (employees, attendanceByEmployee, config, components) =
            await LoadPayrollInputsAsync(dto.Year, dto.Month, cancellationToken);

        var payslips = BuildPayslipsForRun(employees, dto.Year, dto.Month, attendanceByEmployee, config, components);

        var payrollRun = new PayrollRun
        {
            PayrollMonth = payrollMonth,
            Status = PayrollStatus.Draft,
            TotalGrossEarnings = Round2(payslips.Sum(p => p.GrossEarnings)),
            TotalDeductions = Round2(payslips.Sum(p => p.TotalDeductions)),
            TotalNetPay = Round2(payslips.Sum(p => p.NetPay)),
            TotalLopAmount = Round2(payslips.Sum(p => p.LopAmount)),
            ProcessedByUserId = processedByUserId
        };

        var created = await _payrollRepository.CreatePayrollRunWithPayslipsAsync(
            payrollRun,
            payslips,
            cancellationToken);

        return await GetPayrollRunByIdAsync(created.Id, null, null, cancellationToken);
    }

    public async Task<PayrollRunDetailDto> RecalculateDraftPayrollAsync(
        int id,
        int processedByUserId,
        CancellationToken cancellationToken = default)
    {
        var run = await _payrollRepository.GetRunByIdWithPayslipsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Payroll run with ID {id} was not found.");

        if (run.Status != PayrollStatus.Draft)
        {
            throw new ConflictException(
                $"Only Draft payroll runs can be recalculated. Current status is '{run.Status}'.");
        }

        var (year, month) = ParsePayrollMonth(run.PayrollMonth);
        var (employees, attendanceByEmployee, config, components) =
            await LoadPayrollInputsAsync(year, month, cancellationToken);

        var newPayslips = BuildPayslipsForRun(employees, year, month, attendanceByEmployee, config, components);

        run.TotalGrossEarnings = Round2(newPayslips.Sum(p => p.GrossEarnings));
        run.TotalDeductions = Round2(newPayslips.Sum(p => p.TotalDeductions));
        run.TotalNetPay = Round2(newPayslips.Sum(p => p.NetPay));
        run.TotalLopAmount = Round2(newPayslips.Sum(p => p.LopAmount));
        run.ProcessedByUserId = processedByUserId;

        var replaced = await _payrollRepository.ReplaceDraftPayslipsAsync(run, newPayslips, cancellationToken);
        if (!replaced)
        {
            throw new ConflictException("Payroll run status changed while recalculating.");
        }

        return await GetPayrollRunByIdAsync(id, null, null, cancellationToken);
    }

    public async Task<PayrollRunDto> LockPayrollAsync(int id, int userId, CancellationToken cancellationToken = default)
    {
        return await TransitionRunStatusAsync(
            id,
            PayrollStatus.Draft,
            PayrollStatus.Locked,
            userId,
            "Only Draft payroll runs can be locked.",
            cancellationToken);
    }

    public async Task<PayrollRunDto> ApprovePayrollAsync(int id, int userId, CancellationToken cancellationToken = default)
    {
        return await TransitionRunStatusAsync(
            id,
            PayrollStatus.Locked,
            PayrollStatus.Approved,
            userId,
            "Only Locked payroll runs can be approved.",
            cancellationToken);
    }

    public async Task<PayrollRunDto> DisbursePayrollAsync(int id, int userId, CancellationToken cancellationToken = default)
    {
        return await TransitionRunStatusAsync(
            id,
            PayrollStatus.Approved,
            PayrollStatus.Disbursed,
            userId,
            "Only Approved payroll runs can be marked as disbursed.",
            cancellationToken);
    }

    public async Task<List<PayslipDto>> GetPayslipsByRunIdAsync(
        int payrollRunId,
        string? search = null,
        int? departmentId = null,
        CancellationToken cancellationToken = default)
    {
        var detail = await GetPayrollRunByIdAsync(payrollRunId, search, departmentId, cancellationToken);
        return detail.Payslips;
    }

    public async Task<List<PayslipDto>> SearchPayslipsAsync(
        int? year = null,
        int? month = null,
        int? departmentId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (month.HasValue && (month.Value < 1 || month.Value > 12))
        {
            throw new ValidationException("Month filter must be between 1 and 12.");
        }

        var payslips = await _payrollRepository.SearchPayslipsAsync(year, month, departmentId, search, cancellationToken);
        if (payslips.Count == 0)
        {
            return [];
        }

        var attendanceCache = new Dictionary<string, Dictionary<int, List<AttendanceRecord>>>();
        var results = new List<PayslipDto>(payslips.Count);

        foreach (var slip in payslips)
        {
            var monthKey = slip.PayrollRun.PayrollMonth;
            if (!attendanceCache.TryGetValue(monthKey, out var empAttendanceMap))
            {
                var (pYear, pMonth) = ParsePayrollMonth(monthKey);
                var start = new DateOnly(pYear, pMonth, 1);
                var end = new DateOnly(pYear, pMonth, DateTime.DaysInMonth(pYear, pMonth));
                var records = await _payrollRepository.GetAttendanceForMonthAsync(start, end, cancellationToken);
                empAttendanceMap = records.GroupBy(a => a.EmployeeId).ToDictionary(g => g.Key, g => g.ToList());
                attendanceCache[monthKey] = empAttendanceMap;
            }

            var empRecords = empAttendanceMap.TryGetValue(slip.EmployeeId, out var list) ? list : [];
            results.Add(MapPayslipToDto(slip, slip.PayrollRun, empRecords));
        }

        return results;
    }

    public async Task<PayslipDto> GetPayslipByIdAsync(int payslipId, CancellationToken cancellationToken = default)
    {
        var slip = await _payrollRepository.GetPayslipByIdWithDetailsAsync(payslipId, cancellationToken)
            ?? throw new NotFoundException($"Payslip with ID {payslipId} was not found.");

        var (year, month) = ParsePayrollMonth(slip.PayrollRun.PayrollMonth);
        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        var attendance = await _payrollRepository.GetAttendanceForMonthAsync(monthStart, monthEnd, cancellationToken);
        var empRecords = attendance.Where(a => a.EmployeeId == slip.EmployeeId).ToList();

        return MapPayslipToDto(slip, slip.PayrollRun, empRecords);
    }

    public async Task<(byte[] Content, string FileName)> DownloadPayslipPdfAsync(
        int payslipId,
        CancellationToken cancellationToken = default)
    {
        var payslip = await GetPayslipByIdAsync(payslipId, cancellationToken);
        var pdfBytes = _pdfGenerator.GeneratePayslipPdf(payslip);
        var fileName = $"Payslip-{payslip.EmployeeCode}-{payslip.PayrollMonth}.pdf";
        return (pdfBytes, fileName);
    }

    private async Task<(
        List<Employee> Employees,
        Dictionary<int, List<AttendanceRecord>> AttendanceByEmployee,
        SalaryConfiguration Config,
        List<SalaryComponent> Components)> LoadPayrollInputsAsync(
        int year,
        int month,
        CancellationToken cancellationToken)
    {
        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));

        var employees = await _payrollRepository.GetEligibleEmployeesForPeriodAsync(monthEnd, cancellationToken);
        if (employees.Count == 0)
        {
            throw new ValidationException("No active eligible employees found for the selected payroll period.");
        }

        var config = await _salaryRepository.GetActiveConfigurationAsync(cancellationToken)
            ?? await _salaryRepository.CreateConfigurationAsync(new SalaryConfiguration(), cancellationToken);

        var components = await _salaryRepository.GetComponentsByConfigurationIdAsync(config.Id, cancellationToken);
        var attendance = await _payrollRepository.GetAttendanceForMonthAsync(monthStart, monthEnd, cancellationToken);
        var attendanceByEmployee = attendance
            .GroupBy(a => a.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return (employees, attendanceByEmployee, config, components);
    }

    private static List<Payslip> BuildPayslipsForRun(
        List<Employee> employees,
        int year,
        int month,
        Dictionary<int, List<AttendanceRecord>> attendanceByEmployee,
        SalaryConfiguration config,
        List<SalaryComponent> components)
    {
        var payslips = new List<Payslip>(employees.Count);
        foreach (var emp in employees)
        {
            var empRecords = attendanceByEmployee.TryGetValue(emp.Id, out var list) ? list : [];
            payslips.Add(PayrollCalculator.BuildPayslip(emp, year, month, empRecords, config, components));
        }
        return payslips;
    }

    private async Task<PayrollRunDto> TransitionRunStatusAsync(
        int id,
        PayrollStatus expectedStatus,
        PayrollStatus targetStatus,
        int userId,
        string invalidTransitionMessage,
        CancellationToken cancellationToken)
    {
        var run = await _payrollRepository.GetRunByIdWithPayslipsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Payroll run with ID {id} was not found.");

        if (run.Status == targetStatus)
        {
            throw new ConflictException($"Payroll run #{id} is already in '{targetStatus}' status.");
        }

        if (run.Status != expectedStatus)
        {
            throw new ConflictException($"{invalidTransitionMessage} Current status is '{run.Status}'.");
        }

        var transitioned = await _payrollRepository.TryTransitionRunStatusAsync(
            id,
            expectedStatus,
            targetStatus,
            userId,
            cancellationToken);

        if (!transitioned)
        {
            throw new ConflictException("Payroll status changed concurrently. Please refresh and try again.");
        }

        var updated = await _payrollRepository.GetRunByIdWithPayslipsAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to reload updated payroll run.");

        return MapRunToDto(updated);
    }

    private static void ValidatePayrollPeriod(int year, int month)
    {
        if (year < 2000 || year > 2100)
        {
            throw new ValidationException("Payroll year must be between 2000 and 2100.");
        }

        if (month < 1 || month > 12)
        {
            throw new ValidationException("Payroll month must be between 1 and 12.");
        }

        var selectedMonth = new DateOnly(year, month, 1);
        var currentMonth = new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        if (selectedMonth > currentMonth.AddMonths(1))
        {
            throw new ValidationException("Payroll cannot be generated more than one month ahead.");
        }
    }

    private static IEnumerable<Payslip> FilterPayslips(
        IEnumerable<Payslip> payslips,
        string? search,
        int? departmentId)
    {
        var filtered = payslips;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(p =>
                p.Employee.EmployeeCode.ToLowerInvariant().Contains(term) ||
                p.Employee.FirstName.ToLowerInvariant().Contains(term) ||
                p.Employee.LastName.ToLowerInvariant().Contains(term) ||
                ($"{p.Employee.FirstName} {p.Employee.LastName}").ToLowerInvariant().Contains(term));
        }

        if (departmentId.HasValue)
        {
            filtered = filtered.Where(p => p.Employee.DepartmentId == departmentId.Value);
        }

        return filtered.OrderBy(p => p.Employee.EmployeeCode);
    }

    private static PayrollRunDto MapRunToDto(PayrollRun run)
    {
        var (year, month) = ParsePayrollMonth(run.PayrollMonth);

        return new PayrollRunDto
        {
            Id = run.Id,
            PayrollMonth = run.PayrollMonth,
            Year = year,
            Month = month,
            Status = run.Status.ToString(),
            TotalEmployees = run.Payslips.Count,
            TotalGrossEarnings = run.TotalGrossEarnings,
            TotalDeductions = run.TotalDeductions,
            TotalNetPay = run.TotalNetPay,
            TotalLopAmount = run.TotalLopAmount,
            LockedAt = run.LockedAt,
            ApprovedAt = run.ApprovedAt,
            DisbursedAt = run.DisbursedAt,
            ProcessedByUserId = run.ProcessedByUserId,
            ProcessedByName = run.ProcessedByUser?.FullName,
            CreatedAt = run.CreatedAt,
            UpdatedAt = run.UpdatedAt
        };
    }

    private static PayslipDto MapPayslipToDto(
        Payslip slip,
        PayrollRun run,
        IReadOnlyCollection<AttendanceRecord> empAttendance)
    {
        var (year, month) = ParsePayrollMonth(run.PayrollMonth);

        return new PayslipDto
        {
            Id = slip.Id,
            PayrollRunId = slip.PayrollRunId,
            PayrollMonth = run.PayrollMonth,
            Year = year,
            Month = month,
            PayrollStatus = run.Status.ToString(),
            EmployeeId = slip.EmployeeId,
            EmployeeCode = slip.Employee.EmployeeCode,
            EmployeeName = $"{slip.Employee.FirstName} {slip.Employee.LastName}".Trim(),
            DepartmentId = slip.Employee.DepartmentId,
            DepartmentName = slip.Employee.Department?.Name ?? string.Empty,
            Designation = slip.Employee.Designation,
            Shift = slip.Employee.Shift.ToString(),
            TotalDays = slip.TotalDays,
            PaidDays = slip.PaidDays,
            LopDays = slip.LopDays,
            OvertimeHours = slip.OvertimeHours,
            NightShifts = slip.NightShifts,
            PresentDays = empAttendance.Count(a => a.Status == AttendanceStatus.Present),
            HalfDays = empAttendance.Count(a => a.Status == AttendanceStatus.HalfDay),
            AbsentDays = empAttendance.Count(a => a.Status == AttendanceStatus.Absent),
            PaidLeaveDays = empAttendance.Count(a => a.Status == AttendanceStatus.PaidLeave),
            BasicAmount = slip.BasicAmount,
            HraAmount = slip.HraAmount,
            SpecialAllowanceAmount = slip.SpecialAllowanceAmount,
            OvertimeAmount = slip.OvertimeAmount,
            NightAllowanceAmount = slip.NightAllowanceAmount,
            CustomEarningsAmount = slip.CustomEarningsAmount,
            CustomEarnings = DeserializeLineItems(slip.CustomEarningsJson),
            GrossEarnings = slip.GrossEarnings,
            PfAmount = slip.PfAmount,
            EsiAmount = slip.EsiAmount,
            ProfessionalTaxAmount = slip.ProfessionalTaxAmount,
            TdsAmount = slip.TdsAmount,
            CustomDeductionsAmount = slip.CustomDeductionsAmount,
            CustomDeductions = DeserializeLineItems(slip.CustomDeductionsJson),
            TotalDeductions = slip.TotalDeductions,
            NetPay = slip.NetPay,
            LopAmount = slip.LopAmount,
            AttentionFlag = slip.AttentionFlag,
            CreatedAt = slip.CreatedAt,
            UpdatedAt = slip.UpdatedAt
        };
    }

    private static List<PayrollLineItemDto> DeserializeLineItems(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<PayrollLineItemDto>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static (int Year, int Month) ParsePayrollMonth(string payrollMonth)
    {
        if (DateOnly.TryParseExact(
            $"{payrollMonth}-01",
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsed))
        {
            return (parsed.Year, parsed.Month);
        }

        return (DateTime.UtcNow.Year, DateTime.UtcNow.Month);
    }

    private static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
