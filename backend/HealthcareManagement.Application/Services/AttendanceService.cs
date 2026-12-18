using System.Globalization;
using System.Text;
using HealthcareManagement.Application.DTOs.Attendance;
using HealthcareManagement.Application.DTOs.PreAuthorization;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Application.Validators;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Services;

public class AttendanceService : IAttendanceService
{
    private const long MaxCsvFileSizeBytes = 2 * 1024 * 1024;

    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;

    public AttendanceService(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<AttendanceOverviewResponseDto> GetDailyOverviewAsync(
        DateOnly date,
        string? search = null,
        int? departmentId = null,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        var activeEmployees = await _attendanceRepository.GetActiveEmployeesWithDepartmentAsync(cancellationToken);
        var records = await _attendanceRepository.GetByDateAsync(date, cancellationToken);
        var recordByEmployeeId = records.ToDictionary(r => r.EmployeeId);

        var activeIds = activeEmployees.Select(e => e.Id).ToHashSet();
        var activeRecords = records.Where(r => activeIds.Contains(r.EmployeeId)).ToList();

        var overview = new AttendanceOverviewResponseDto
        {
            Date = date,
            TotalActiveEmployees = activeEmployees.Count,
            PresentCount = activeRecords.Count(r => r.Status == AttendanceStatus.Present),
            AbsentCount = activeRecords.Count(r => r.Status == AttendanceStatus.Absent),
            HalfDayCount = activeRecords.Count(r => r.Status == AttendanceStatus.HalfDay),
            PaidLeaveCount = activeRecords.Count(r => r.Status == AttendanceStatus.PaidLeave),
            NotMarkedCount = Math.Max(0, activeEmployees.Count - activeRecords.Count)
        };

        var rows = new List<DailyAttendanceItemDto>();
        foreach (var emp in activeEmployees)
        {
            recordByEmployeeId.TryGetValue(emp.Id, out var rec);
            rows.Add(BuildDailyItem(emp, rec, date));
        }

        foreach (var extraRec in records.Where(r => !activeIds.Contains(r.EmployeeId)))
        {
            rows.Add(BuildDailyItem(extraRec.Employee, extraRec, date));
        }

        IEnumerable<DailyAttendanceItemDto> filtered = rows;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(item =>
                item.EmployeeCode.ToLowerInvariant().Contains(term) ||
                item.EmployeeName.ToLowerInvariant().Contains(term));
        }

        if (departmentId.HasValue)
        {
            filtered = filtered.Where(item => item.DepartmentId == departmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var statusTrimmed = status.Trim();
            filtered = filtered.Where(item =>
                item.Status.Equals(statusTrimmed, StringComparison.OrdinalIgnoreCase));
        }

        overview.Items = filtered.OrderBy(item => item.EmployeeCode).ToList();
        return overview;
    }

    public async Task<List<AttendanceRecordDto>> GetByDateRangeAsync(
        DateOnly fromDate,
        DateOnly toDate,
        int? departmentId = null,
        string? status = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (toDate < fromDate)
        {
            throw new ValidationException("End date cannot be earlier than start date.");
        }

        if (toDate.DayNumber - fromDate.DayNumber > 366)
        {
            throw new ValidationException("Date range cannot exceed 366 days.");
        }

        AttendanceStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<AttendanceStatus>(status.Trim(), ignoreCase: true, out var statusEnum))
            {
                throw new ValidationException("Invalid attendance status filter.");
            }
            parsedStatus = statusEnum;
        }

        var records = await _attendanceRepository.GetByDateRangeAsync(
            fromDate,
            toDate,
            departmentId,
            parsedStatus,
            search?.Trim(),
            cancellationToken);

        return records.Select(MapToRecordDto).ToList();
    }

    public async Task<AttendanceRecordDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var record = await _attendanceRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Attendance record with ID {id} was not found.");

        return MapToRecordDto(record);
    }

    public async Task<List<AttendanceRecordDto>> GetByEmployeeAsync(
        int employeeId,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdWithDepartmentAsync(employeeId, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {employeeId} was not found.");

        if (fromDate.HasValue && toDate.HasValue && toDate.Value < fromDate.Value)
        {
            throw new ValidationException("End date cannot be earlier than start date.");
        }

        var records = await _attendanceRepository.GetByEmployeeAsync(employee.Id, fromDate, toDate, cancellationToken);
        return records.Select(MapToRecordDto).ToList();
    }

    public async Task<MonthlyAttendanceSummaryDto> GetMonthlySummaryAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        if (year < 2000 || year > 2100)
        {
            throw new ValidationException("Year must be between 2000 and 2100.");
        }

        if (month < 1 || month > 12)
        {
            throw new ValidationException("Month must be between 1 and 12.");
        }

        var employee = await _employeeRepository.GetByIdWithDepartmentAsync(employeeId, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {employeeId} was not found.");

        var daysInMonth = DateTime.DaysInMonth(year, month);
        var fromDate = new DateOnly(year, month, 1);
        var toDate = new DateOnly(year, month, daysInMonth);

        var records = await _attendanceRepository.GetByEmployeeAsync(employeeId, fromDate, toDate, cancellationToken);
        var recordByDate = records.ToDictionary(r => r.Date);

        var holidays = await _attendanceRepository.GetHolidaysInRangeAsync(fromDate, toDate, cancellationToken);
        var holidayByDate = holidays.ToDictionary(h => h.Date);

        var summary = new MonthlyAttendanceSummaryDto
        {
            EmployeeId = employee.Id,
            EmployeeCode = employee.EmployeeCode,
            EmployeeName = $"{employee.FirstName} {employee.LastName}".Trim(),
            DepartmentName = employee.Department?.Name ?? string.Empty,
            Shift = employee.Shift.ToString(),
            Year = year,
            Month = month,
            DaysInMonth = daysInMonth
        };

        for (var day = 1; day <= daysInMonth; day++)
        {
            var currentDate = new DateOnly(year, month, day);
            var isWeekend = currentDate.DayOfWeek == DayOfWeek.Sunday;
            var hasHoliday = holidayByDate.TryGetValue(currentDate, out var holiday);
            var hasRecord = recordByDate.TryGetValue(currentDate, out var record);

            string displayStatus;
            if (hasRecord && record is not null)
            {
                displayStatus = record.Status.ToString();
                switch (record.Status)
                {
                    case AttendanceStatus.Present:
                        summary.TotalPresentDays++;
                        break;
                    case AttendanceStatus.Absent:
                        summary.TotalAbsentDays++;
                        break;
                    case AttendanceStatus.HalfDay:
                        summary.TotalHalfDays++;
                        break;
                    case AttendanceStatus.PaidLeave:
                        summary.TotalPaidLeaveDays++;
                        break;
                }

                if (record.IsLate)
                {
                    summary.TotalLateDays++;
                }
                summary.TotalWorkedHours += record.WorkedHours;
            }
            else if (hasHoliday)
            {
                displayStatus = "Holiday";
            }
            else if (isWeekend)
            {
                displayStatus = "WeeklyOff";
            }
            else
            {
                displayStatus = "NotMarked";
            }

            summary.Days.Add(new MonthlyAttendanceDayDto
            {
                Date = currentDate,
                DayOfWeek = currentDate.DayOfWeek.ToString()[..3],
                DisplayStatus = displayStatus,
                IsWeekend = isWeekend,
                IsHoliday = hasHoliday,
                HolidayName = holiday?.Name,
                CheckInTime = record?.CheckInTime,
                CheckOutTime = record?.CheckOutTime,
                WorkedHours = record?.WorkedHours ?? 0m,
                IsLate = record?.IsLate ?? false,
                IsManualOverride = record?.IsManualOverride ?? false
            });
        }

        summary.TotalWorkedHours = Math.Round(summary.TotalWorkedHours, 2);
        return summary;
    }

    public async Task<AttendanceRecordDto> MarkAttendanceAsync(
        MarkAttendanceDto dto,
        CancellationToken cancellationToken = default)
    {
        AttendanceValidator.ValidateDateNotFuture(dto.Date);

        var employee = await RequireActiveEmployeeAsync(dto.EmployeeId, cancellationToken);
        AttendanceValidator.ValidateStatusAndTimes(AttendanceStatus.Present, dto.CheckInTime, null, employee.Shift);
        AttendanceValidator.ValidateStatusAndTimes(dto.Status, dto.CheckInTime, dto.CheckOutTime, employee.Shift);

        var existing = await _attendanceRepository.GetByEmployeeAndDateAsync(dto.EmployeeId, dto.Date, cancellationToken);
        if (existing is not null)
        {
            throw new ConflictException(
                $"Attendance record already exists for {employee.EmployeeCode} on {dto.Date:yyyy-MM-dd}. Use update to modify it.");
        }

        var workedHours = AttendanceValidator.CalculateWorkedHours(dto.Status, dto.CheckInTime, dto.CheckOutTime, employee.Shift);
        var isLate = AttendanceValidator.CalculateIsLate(employee.Shift, dto.Status, dto.CheckInTime);

        var record = new AttendanceRecord
        {
            EmployeeId = employee.Id,
            Date = dto.Date,
            Status = dto.Status,
            CheckInTime = dto.Status is AttendanceStatus.Absent or AttendanceStatus.PaidLeave ? null : dto.CheckInTime,
            CheckOutTime = dto.Status is AttendanceStatus.Absent or AttendanceStatus.PaidLeave ? null : dto.CheckOutTime,
            WorkedHours = workedHours,
            IsLate = isLate,
            IsManualOverride = true,
            Remarks = string.IsNullOrWhiteSpace(dto.Remarks) ? null : dto.Remarks.Trim()
        };

        await _attendanceRepository.AddAsync(record, cancellationToken);

        var created = await _attendanceRepository.GetByIdWithDetailsAsync(record.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to load created attendance record.");

        return MapToRecordDto(created);
    }

    public async Task<AttendanceRecordDto> CheckInAsync(CheckInDto dto, CancellationToken cancellationToken = default)
    {
        AttendanceValidator.ValidateDateNotFuture(dto.Date);

        var employee = await RequireActiveEmployeeAsync(dto.EmployeeId, cancellationToken);
        AttendanceValidator.ValidateStatusAndTimes(AttendanceStatus.Present, dto.CheckInTime, null, employee.Shift);

        var existing = await _attendanceRepository.GetByEmployeeAndDateAsync(dto.EmployeeId, dto.Date, cancellationToken);
        if (existing is not null)
        {
            throw new ConflictException(
                $"Check-in or attendance already exists for {employee.EmployeeCode} on {dto.Date:yyyy-MM-dd}.");
        }

        var isLate = AttendanceValidator.CalculateIsLate(employee.Shift, AttendanceStatus.Present, dto.CheckInTime);

        var record = new AttendanceRecord
        {
            EmployeeId = employee.Id,
            Date = dto.Date,
            Status = AttendanceStatus.Present,
            CheckInTime = dto.CheckInTime,
            CheckOutTime = null,
            WorkedHours = 0m,
            IsLate = isLate,
            IsManualOverride = false,
            Remarks = string.IsNullOrWhiteSpace(dto.Remarks) ? null : dto.Remarks.Trim()
        };

        await _attendanceRepository.AddAsync(record, cancellationToken);

        var created = await _attendanceRepository.GetByIdWithDetailsAsync(record.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to load check-in record.");

        return MapToRecordDto(created);
    }

    public async Task<AttendanceRecordDto> CheckOutAsync(CheckOutDto dto, CancellationToken cancellationToken = default)
    {
        AttendanceValidator.ValidateDateNotFuture(dto.Date);

        var employee = await RequireActiveEmployeeAsync(dto.EmployeeId, cancellationToken);

        var existing = await _attendanceRepository.GetByEmployeeAndDateAsync(dto.EmployeeId, dto.Date, cancellationToken);
        if (existing is null || !existing.CheckInTime.HasValue)
        {
            throw new ValidationException(
                $"Cannot record check-out because no check-in exists for {employee.EmployeeCode} on {dto.Date:yyyy-MM-dd}.");
        }

        if (existing.CheckOutTime.HasValue)
        {
            throw new ConflictException(
                $"Check-out has already been recorded for {employee.EmployeeCode} on {dto.Date:yyyy-MM-dd}.");
        }

        if (!AttendanceValidator.IsValidCheckOutForShift(employee.Shift, dto.CheckOutTime, out var windowError))
        {
            throw new ValidationException("Attendance validation failed.", new Dictionary<string, string[]>
            {
                ["CheckOutTime"] = [windowError]
            });
        }

        if (!AttendanceValidator.IsValidShiftTimeRange(employee.Shift, existing.CheckInTime.Value, dto.CheckOutTime, out var timeError))
        {
            throw new ValidationException("Attendance validation failed.", new Dictionary<string, string[]>
            {
                ["CheckOutTime"] = [timeError]
            });
        }

        existing.CheckOutTime = dto.CheckOutTime;
        existing.WorkedHours = AttendanceValidator.CalculateWorkedHours(
            existing.Status,
            existing.CheckInTime,
            existing.CheckOutTime,
            employee.Shift);

        if (!string.IsNullOrWhiteSpace(dto.Remarks))
        {
            existing.Remarks = dto.Remarks.Trim();
        }

        await _attendanceRepository.UpdateAsync(existing, cancellationToken);

        var updated = await _attendanceRepository.GetByIdWithDetailsAsync(existing.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to reload updated check-out record.");

        return MapToRecordDto(updated);
    }

    public async Task<AttendanceRecordDto> UpdateAttendanceAsync(
        int id,
        UpdateAttendanceDto dto,
        CancellationToken cancellationToken = default)
    {
        var existing = await _attendanceRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Attendance record with ID {id} was not found.");

        AttendanceValidator.ValidateStatusAndTimes(dto.Status, dto.CheckInTime, dto.CheckOutTime, existing.Employee.Shift);

        existing.Status = dto.Status;
        existing.CheckInTime = dto.Status is AttendanceStatus.Absent or AttendanceStatus.PaidLeave ? null : dto.CheckInTime;
        existing.CheckOutTime = dto.Status is AttendanceStatus.Absent or AttendanceStatus.PaidLeave ? null : dto.CheckOutTime;
        existing.WorkedHours = AttendanceValidator.CalculateWorkedHours(
            existing.Status,
            existing.CheckInTime,
            existing.CheckOutTime,
            existing.Employee.Shift);
        existing.IsLate = AttendanceValidator.CalculateIsLate(
            existing.Employee.Shift,
            existing.Status,
            existing.CheckInTime);
        existing.IsManualOverride = true;
        existing.Remarks = string.IsNullOrWhiteSpace(dto.Remarks) ? null : dto.Remarks.Trim();

        await _attendanceRepository.UpdateAsync(existing, cancellationToken);
        return MapToRecordDto(existing);
    }

    public async Task<AttendanceCsvImportResultDto> ImportCsvAsync(
        UploadedFileDto file,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length <= 0)
        {
            throw new ValidationException("Please upload a non-empty CSV file.");
        }

        if (file.Length > MaxCsvFileSizeBytes)
        {
            throw new ValidationException("CSV file cannot exceed 2 MB.");
        }

        var extension = Path.GetExtension(file.FileName);
        if (!string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Only .csv files are supported for attendance import.");
        }

        if (file.Content.CanSeek)
        {
            file.Content.Position = 0;
        }

        using var reader = new StreamReader(file.Content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var rawText = await reader.ReadToEndAsync(cancellationToken);

        var lines = rawText
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        if (lines.Count < 2)
        {
            throw new ValidationException("CSV file must include a header row and at least one attendance row.");
        }

        var headers = SplitCsvLine(lines[0])
            .Select(h => h.Trim().ToLowerInvariant())
            .ToList();

        var codeIndex = headers.FindIndex(h => h is "employeecode" or "employee_code" or "empcode" or "emp_code");
        var dateIndex = headers.FindIndex(h => h is "date" or "attendancedate" or "attendance_date");
        var statusIndex = headers.FindIndex(h => h is "status" or "attendancestatus" or "attendance_status");
        var checkInIndex = headers.FindIndex(h => h is "checkintime" or "check_in_time" or "checkin");
        var checkOutIndex = headers.FindIndex(h => h is "checkouttime" or "check_out_time" or "checkout");
        var remarksIndex = headers.FindIndex(h => h is "remarks" or "notes");

        if (codeIndex < 0 || dateIndex < 0 || statusIndex < 0)
        {
            throw new ValidationException(
                "Invalid CSV headers. Required columns: EmployeeCode, Date, Status (optional: CheckInTime, CheckOutTime, Remarks).");
        }

        var allEmployees = await _attendanceRepository.GetAllEmployeesWithDepartmentAsync(cancellationToken);
        var employeeByCode = allEmployees.ToDictionary(e => e.EmployeeCode.ToUpperInvariant());

        var errors = new List<string>();
        var parsedRows = new List<(Employee Employee, DateOnly Date, AttendanceStatus Status, TimeOnly? CheckIn, TimeOnly? CheckOut, string? Remarks)>();
        var seenKeys = new HashSet<(int EmployeeId, DateOnly Date)>();

        for (var i = 1; i < lines.Count; i++)
        {
            var rowNumber = i + 1;
            var cells = SplitCsvLine(lines[i]);

            var codeRaw = GetCell(cells, codeIndex).ToUpperInvariant();
            var dateRaw = GetCell(cells, dateIndex);
            var statusRaw = GetCell(cells, statusIndex);
            var checkInRaw = checkInIndex >= 0 ? GetCell(cells, checkInIndex) : string.Empty;
            var checkOutRaw = checkOutIndex >= 0 ? GetCell(cells, checkOutIndex) : string.Empty;
            var remarksRaw = remarksIndex >= 0 ? GetCell(cells, remarksIndex) : string.Empty;

            if (string.IsNullOrWhiteSpace(codeRaw) || !employeeByCode.TryGetValue(codeRaw, out var employee))
            {
                errors.Add($"Row {rowNumber}: EmployeeCode '{codeRaw}' was not found.");
                continue;
            }

            if (employee.EmploymentStatus != EmploymentStatus.Active)
            {
                errors.Add($"Row {rowNumber}: Employee '{codeRaw}' is not Active.");
                continue;
            }

            var acceptedDateFormats = new[] { "yyyy-MM-dd", "dd-MM-yyyy", "dd/MM/yyyy", "MM/dd/yyyy", "d-M-yyyy", "d/M/yyyy" };
            if (!DateOnly.TryParseExact(dateRaw, acceptedDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate) &&
                !DateOnly.TryParse(dateRaw, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDate))
            {
                errors.Add($"Row {rowNumber}: Invalid Date '{dateRaw}'. Expected YYYY-MM-DD.");
                continue;
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (parsedDate > today)
            {
                errors.Add($"Row {rowNumber}: Date '{parsedDate:yyyy-MM-dd}' cannot be in the future.");
                continue;
            }

            if (!TryParseCsvStatus(statusRaw, out var parsedStatus))
            {
                errors.Add($"Row {rowNumber}: Invalid Status '{statusRaw}'. Allowed: Present, Absent, HalfDay, PaidLeave.");
                continue;
            }

            TimeOnly? checkInTime = null;
            if (!string.IsNullOrWhiteSpace(checkInRaw))
            {
                if (!TimeOnly.TryParse(checkInRaw, CultureInfo.InvariantCulture, out var parsedIn))
                {
                    errors.Add($"Row {rowNumber}: Invalid CheckInTime '{checkInRaw}'. Expected HH:mm.");
                    continue;
                }
                checkInTime = parsedIn;
            }

            TimeOnly? checkOutTime = null;
            if (!string.IsNullOrWhiteSpace(checkOutRaw))
            {
                if (!TimeOnly.TryParse(checkOutRaw, CultureInfo.InvariantCulture, out var parsedOut))
                {
                    errors.Add($"Row {rowNumber}: Invalid CheckOutTime '{checkOutRaw}'. Expected HH:mm.");
                    continue;
                }
                checkOutTime = parsedOut;
            }

            if (parsedStatus is AttendanceStatus.Absent or AttendanceStatus.PaidLeave &&
                (checkInTime.HasValue || checkOutTime.HasValue))
            {
                errors.Add($"Row {rowNumber}: CheckInTime/CheckOutTime cannot be provided for {parsedStatus}.");
                continue;
            }

            if (checkOutTime.HasValue && !checkInTime.HasValue)
            {
                errors.Add($"Row {rowNumber}: CheckOutTime requires CheckInTime.");
                continue;
            }

            if (checkInTime.HasValue &&
                !AttendanceValidator.IsValidCheckInForShift(employee.Shift, checkInTime.Value, out var csvInError))
            {
                errors.Add($"Row {rowNumber}: {csvInError}");
                continue;
            }

            if (checkOutTime.HasValue &&
                !AttendanceValidator.IsValidCheckOutForShift(employee.Shift, checkOutTime.Value, out var csvOutError))
            {
                errors.Add($"Row {rowNumber}: {csvOutError}");
                continue;
            }

            if (checkInTime.HasValue && checkOutTime.HasValue &&
                !AttendanceValidator.IsValidShiftTimeRange(employee.Shift, checkInTime.Value, checkOutTime.Value, out var csvTimeError))
            {
                errors.Add($"Row {rowNumber}: {csvTimeError}");
                continue;
            }

            if (!seenKeys.Add((employee.Id, parsedDate)))
            {
                errors.Add($"Row {rowNumber}: Duplicate entry in CSV for '{codeRaw}' on {parsedDate:yyyy-MM-dd}.");
                continue;
            }

            var existingRecord = await _attendanceRepository.GetByEmployeeAndDateAsync(
                employee.Id,
                parsedDate,
                cancellationToken);

            if (existingRecord is not null)
            {
                errors.Add($"Row {rowNumber}: Attendance already exists in SQL Server for '{codeRaw}' on {parsedDate:yyyy-MM-dd}.");
                continue;
            }

            parsedRows.Add((
                employee,
                parsedDate,
                parsedStatus,
                checkInTime,
                checkOutTime,
                string.IsNullOrWhiteSpace(remarksRaw) ? null : remarksRaw.Trim()));
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(
                $"CSV validation failed with {errors.Count} error(s). No records were imported.",
                new Dictionary<string, string[]>
                {
                    ["CsvFile"] = errors.ToArray()
                });
        }

        var recordsToInsert = parsedRows.Select(row => new AttendanceRecord
        {
            EmployeeId = row.Employee.Id,
            Date = row.Date,
            Status = row.Status,
            CheckInTime = row.CheckIn,
            CheckOutTime = row.CheckOut,
            WorkedHours = AttendanceValidator.CalculateWorkedHours(row.Status, row.CheckIn, row.CheckOut, row.Employee.Shift),
            IsLate = AttendanceValidator.CalculateIsLate(row.Employee.Shift, row.Status, row.CheckIn),
            IsManualOverride = true,
            Remarks = row.Remarks
        }).ToList();

        await _attendanceRepository.AddRangeAsync(recordsToInsert, cancellationToken);

        return new AttendanceCsvImportResultDto
        {
            TotalRowsProcessed = lines.Count - 1,
            ImportedCount = recordsToInsert.Count,
            Errors = new List<string>()
        };
    }

    public async Task<(byte[] Content, string FileName)> ExportCsvAsync(
        DateOnly date,
        string? search = null,
        int? departmentId = null,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        var overview = await GetDailyOverviewAsync(date, search, departmentId, status, cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("Date,EmployeeCode,EmployeeName,Department,Shift,Status,CheckInTime,CheckOutTime,WorkedHours,IsLate,IsManualOverride,Remarks");

        foreach (var item in overview.Items)
        {
            var checkIn = item.CheckInTime.HasValue ? item.CheckInTime.Value.ToString("HH:mm") : string.Empty;
            var checkOut = item.CheckOutTime.HasValue ? item.CheckOutTime.Value.ToString("HH:mm") : string.Empty;

            sb.AppendLine(string.Join(",",
                EscapeCsv(item.Date.ToString("yyyy-MM-dd")),
                EscapeCsv(item.EmployeeCode),
                EscapeCsv(item.EmployeeName),
                EscapeCsv(item.DepartmentName),
                EscapeCsv(item.Shift),
                EscapeCsv(item.Status),
                EscapeCsv(checkIn),
                EscapeCsv(checkOut),
                item.WorkedHours.ToString("0.00", CultureInfo.InvariantCulture),
                item.IsLate ? "Yes" : "No",
                item.IsManualOverride ? "Yes" : "No",
                EscapeCsv(item.Remarks ?? string.Empty)));
        }

        var fileName = $"attendance-{date:yyyy-MM-dd}.csv";
        return (Encoding.UTF8.GetBytes(sb.ToString()), fileName);
    }

    private async Task<Employee> RequireActiveEmployeeAsync(int employeeId, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdWithDepartmentAsync(employeeId, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {employeeId} was not found.");

        if (employee.EmploymentStatus != EmploymentStatus.Active)
        {
            throw new ValidationException("Attendance validation failed.", new Dictionary<string, string[]>
            {
                ["EmployeeId"] = [$"Employee {employee.EmployeeCode} is {employee.EmploymentStatus} and cannot receive new attendance."]
            });
        }

        return employee;
    }

    private static DailyAttendanceItemDto BuildDailyItem(Employee emp, AttendanceRecord? rec, DateOnly date) => new()
    {
        AttendanceId = rec?.Id,
        EmployeeId = emp.Id,
        EmployeeCode = emp.EmployeeCode,
        EmployeeName = $"{emp.FirstName} {emp.LastName}".Trim(),
        DepartmentId = emp.DepartmentId,
        DepartmentName = emp.Department?.Name ?? string.Empty,
        Shift = emp.Shift.ToString(),
        EmploymentStatus = emp.EmploymentStatus.ToString(),
        Date = date,
        CheckInTime = rec?.CheckInTime,
        CheckOutTime = rec?.CheckOutTime,
        WorkedHours = rec?.WorkedHours ?? 0m,
        Status = rec is not null ? rec.Status.ToString() : "NotMarked",
        IsLate = rec?.IsLate ?? false,
        IsManualOverride = rec?.IsManualOverride ?? false,
        Remarks = rec?.Remarks
    };

    private static AttendanceRecordDto MapToRecordDto(AttendanceRecord rec) => new()
    {
        Id = rec.Id,
        EmployeeId = rec.EmployeeId,
        EmployeeCode = rec.Employee.EmployeeCode,
        EmployeeName = $"{rec.Employee.FirstName} {rec.Employee.LastName}".Trim(),
        DepartmentId = rec.Employee.DepartmentId,
        DepartmentName = rec.Employee.Department?.Name ?? string.Empty,
        Shift = rec.Employee.Shift.ToString(),
        Date = rec.Date,
        Status = rec.Status.ToString(),
        CheckInTime = rec.CheckInTime,
        CheckOutTime = rec.CheckOutTime,
        WorkedHours = rec.WorkedHours,
        IsLate = rec.IsLate,
        IsManualOverride = rec.IsManualOverride,
        Remarks = rec.Remarks,
        CreatedAt = rec.CreatedAt,
        UpdatedAt = rec.UpdatedAt
    };

    private static bool TryParseCsvStatus(string raw, out AttendanceStatus status)
    {
        switch (raw.Trim().ToLowerInvariant())
        {
            case "p":
            case "present":
                status = AttendanceStatus.Present;
                return true;
            case "a":
            case "absent":
                status = AttendanceStatus.Absent;
                return true;
            case "h":
            case "halfday":
            case "half day":
            case "half-day":
                status = AttendanceStatus.HalfDay;
                return true;
            case "l":
            case "paidleave":
            case "paid leave":
            case "paid-leave":
                status = AttendanceStatus.PaidLeave;
                return true;
            default:
                status = default;
                return false;
        }
    }

    private static List<string> SplitCsvLine(string line)
    {
        var values = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                values.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        values.Add(current.ToString().Trim());
        return values;
    }

    private static string GetCell(List<string> cells, int index)
    {
        return index >= 0 && index < cells.Count ? cells[index].Trim() : string.Empty;
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
