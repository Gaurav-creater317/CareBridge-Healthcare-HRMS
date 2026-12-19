using HealthcareManagement.Application.DTOs.Leave;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Application.Validators;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Services;

public class LeaveRequestService : ILeaveRequestService
{
    private readonly ILeaveRequestRepository _leaveRepository;
    private readonly IEmployeeRepository _employeeRepository;

    public LeaveRequestService(
        ILeaveRequestRepository leaveRepository,
        IEmployeeRepository employeeRepository)
    {
        _leaveRepository = leaveRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<LeaveListResponseDto> GetAllAsync(
        string? search = null,
        int? departmentId = null,
        string? leaveType = null,
        string? status = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        if (fromDate.HasValue && toDate.HasValue && toDate.Value < fromDate.Value)
        {
            throw new ValidationException("End date filter cannot be earlier than start date filter.");
        }

        LeaveType? parsedLeaveType = null;
        if (!string.IsNullOrWhiteSpace(leaveType))
        {
            if (!Enum.TryParse<LeaveType>(leaveType.Trim(), ignoreCase: true, out var ltEnum) ||
                !Enum.IsDefined(typeof(LeaveType), ltEnum))
            {
                throw new ValidationException("Invalid leave type filter.");
            }
            parsedLeaveType = ltEnum;
        }

        LeaveStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<LeaveStatus>(status.Trim(), ignoreCase: true, out var statusEnum) ||
                !Enum.IsDefined(typeof(LeaveStatus), statusEnum))
            {
                throw new ValidationException("Invalid leave status filter.");
            }
            parsedStatus = statusEnum;
        }

        var allRequests = await _leaveRepository.GetAllWithDetailsAsync(cancellationToken);

        var response = new LeaveListResponseDto
        {
            TotalRequests = allRequests.Count,
            PendingCount = allRequests.Count(l => l.Status == LeaveStatus.Pending),
            ApprovedCount = allRequests.Count(l => l.Status == LeaveStatus.Approved),
            RejectedCount = allRequests.Count(l => l.Status == LeaveStatus.Rejected)
        };

        var holidayDates = new HashSet<DateOnly>();
        if (allRequests.Count > 0)
        {
            var minDate = allRequests.Min(l => l.FromDate);
            var maxDate = allRequests.Max(l => l.ToDate);
            var holidays = await _leaveRepository.GetHolidaysInRangeAsync(minDate, maxDate, cancellationToken);
            holidayDates = holidays.Select(h => h.Date).ToHashSet();
        }

        IEnumerable<LeaveRequest> filtered = allRequests;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            filtered = filtered.Where(l =>
                l.Employee.EmployeeCode.ToLowerInvariant().Contains(term) ||
                l.Employee.FirstName.ToLowerInvariant().Contains(term) ||
                l.Employee.LastName.ToLowerInvariant().Contains(term) ||
                ($"{l.Employee.FirstName} {l.Employee.LastName}").ToLowerInvariant().Contains(term));
        }

        if (departmentId.HasValue)
        {
            filtered = filtered.Where(l => l.Employee.DepartmentId == departmentId.Value);
        }

        if (parsedLeaveType.HasValue)
        {
            filtered = filtered.Where(l => l.LeaveType == parsedLeaveType.Value);
        }

        if (parsedStatus.HasValue)
        {
            filtered = filtered.Where(l => l.Status == parsedStatus.Value);
        }

        if (fromDate.HasValue)
        {
            filtered = filtered.Where(l => l.ToDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            filtered = filtered.Where(l => l.FromDate <= toDate.Value);
        }

        response.Items = filtered
            .Select(l => MapToDto(l, holidayDates))
            .ToList();

        return response;
    }

    public async Task<LeaveRequestDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var leave = await _leaveRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Leave request with ID {id} was not found.");

        var holidays = await _leaveRepository.GetHolidaysInRangeAsync(leave.FromDate, leave.ToDate, cancellationToken);
        var holidayDates = holidays.Select(h => h.Date).ToHashSet();

        return MapToDto(leave, holidayDates);
    }

    public async Task<LeaveRequestDto> CreateAsync(CreateLeaveRequestDto dto, CancellationToken cancellationToken = default)
    {
        LeaveRequestValidator.ValidateCreateRequest(dto);

        var employee = await _employeeRepository.GetByIdWithDepartmentAsync(dto.EmployeeId, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {dto.EmployeeId} was not found.");

        if (employee.EmploymentStatus != EmploymentStatus.Active)
        {
            throw new ValidationException(
                $"Cannot apply leave for {employee.EmployeeCode} because employment status is '{employee.EmploymentStatus}'.");
        }

        var holidays = await _leaveRepository.GetHolidaysInRangeAsync(dto.FromDate, dto.ToDate, cancellationToken);
        var holidayDates = holidays.Select(h => h.Date).ToHashSet();
        var eligibleDates = LeaveRequestValidator.GetEligibleWorkingDates(dto.FromDate, dto.ToDate, holidayDates);

        if (eligibleDates.Count == 0)
        {
            throw new ValidationException("Selected date range contains no working days (only Sundays or public holidays).");
        }

        var hasOverlap = await _leaveRepository.HasOverlappingRequestAsync(
            employee.Id,
            dto.FromDate,
            dto.ToDate,
            cancellationToken);

        if (hasOverlap)
        {
            throw new ConflictException(
                $"Employee {employee.EmployeeCode} already has a Pending or Approved leave request overlapping {dto.FromDate:yyyy-MM-dd} to {dto.ToDate:yyyy-MM-dd}.");
        }

        var leave = new LeaveRequest
        {
            EmployeeId = employee.Id,
            LeaveType = dto.LeaveType,
            FromDate = dto.FromDate,
            ToDate = dto.ToDate,
            Reason = dto.Reason.Trim(),
            Status = LeaveStatus.Pending
        };

        await _leaveRepository.AddAsync(leave, cancellationToken);

        var created = await _leaveRepository.GetByIdWithDetailsAsync(leave.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to load created leave request.");

        return MapToDto(created, holidayDates);
    }

    public async Task<LeaveApprovalResultDto> ApproveAsync(
        int id,
        int reviewerUserId,
        ApproveLeaveRequestDto? dto,
        CancellationToken cancellationToken = default)
    {
        var existing = await _leaveRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Leave request with ID {id} was not found.");

        if (existing.Status == LeaveStatus.Approved)
        {
            throw new ConflictException("This leave request has already been approved.");
        }

        if (existing.Status == LeaveStatus.Rejected)
        {
            throw new ConflictException("Rejected leave requests cannot be approved.");
        }

        if (existing.Employee.EmploymentStatus != EmploymentStatus.Active)
        {
            throw new ValidationException(
                $"Cannot approve leave for {existing.Employee.EmployeeCode} because employment status is '{existing.Employee.EmploymentStatus}'.");
        }

        var holidays = await _leaveRepository.GetHolidaysInRangeAsync(existing.FromDate, existing.ToDate, cancellationToken);
        var holidayDates = holidays.Select(h => h.Date).ToHashSet();
        var eligibleDates = LeaveRequestValidator.GetEligibleWorkingDates(existing.FromDate, existing.ToDate, holidayDates);

        var notes = string.IsNullOrWhiteSpace(dto?.ReviewerNotes) ? null : dto.ReviewerNotes.Trim();

        var (transitioned, markedCount, preservedCount, preservedDates) =
            await _leaveRepository.ApproveWithAttendanceTransactionAsync(
                existing.Id,
                reviewerUserId,
                notes,
                eligibleDates,
                cancellationToken);

        if (!transitioned)
        {
            throw new ConflictException("Leave request status has already been updated by another action.");
        }

        var updated = await _leaveRepository.GetByIdWithDetailsAsync(existing.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to reload approved leave request.");

        var message = preservedCount > 0
            ? $"Leave approved. {markedCount} day(s) marked as PaidLeave in attendance; {preservedCount} existing attendance record(s) preserved."
            : $"Leave approved and {markedCount} working day(s) marked as PaidLeave in attendance.";

        return new LeaveApprovalResultDto
        {
            LeaveRequest = MapToDto(updated, holidayDates),
            AttendanceDaysMarked = markedCount,
            AttendanceDaysPreserved = preservedCount,
            PreservedDates = preservedDates,
            Message = message
        };
    }

    public async Task<LeaveRequestDto> RejectAsync(
        int id,
        int reviewerUserId,
        RejectLeaveRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.ReviewerNotes) || dto.ReviewerNotes.Trim().Length < 3)
        {
            throw new ValidationException("Rejection validation failed.", new Dictionary<string, string[]>
            {
                ["ReviewerNotes"] = ["Rejection reason must be between 3 and 500 characters."]
            });
        }

        var existing = await _leaveRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Leave request with ID {id} was not found.");

        if (existing.Status == LeaveStatus.Approved)
        {
            throw new ConflictException("Approved leave requests cannot be rejected.");
        }

        if (existing.Status == LeaveStatus.Rejected)
        {
            throw new ConflictException("This leave request has already been rejected.");
        }

        var transitioned = await _leaveRepository.TryRejectAsync(
            existing.Id,
            reviewerUserId,
            dto.ReviewerNotes.Trim(),
            cancellationToken);

        if (!transitioned)
        {
            throw new ConflictException("Leave request status has already been updated by another action.");
        }

        var updated = await _leaveRepository.GetByIdWithDetailsAsync(existing.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to reload rejected leave request.");

        var holidays = await _leaveRepository.GetHolidaysInRangeAsync(updated.FromDate, updated.ToDate, cancellationToken);
        var holidayDates = holidays.Select(h => h.Date).ToHashSet();

        return MapToDto(updated, holidayDates);
    }

    private static LeaveRequestDto MapToDto(LeaveRequest leave, IReadOnlyCollection<DateOnly> holidayDates)
    {
        var leaveDays = LeaveRequestValidator
            .GetEligibleWorkingDates(leave.FromDate, leave.ToDate, holidayDates)
            .Count;

        return new LeaveRequestDto
        {
            Id = leave.Id,
            EmployeeId = leave.EmployeeId,
            EmployeeCode = leave.Employee.EmployeeCode,
            EmployeeName = $"{leave.Employee.FirstName} {leave.Employee.LastName}".Trim(),
            Designation = leave.Employee.Designation,
            DepartmentId = leave.Employee.DepartmentId,
            DepartmentName = leave.Employee.Department?.Name ?? string.Empty,
            LeaveType = leave.LeaveType.ToString(),
            FromDate = leave.FromDate,
            ToDate = leave.ToDate,
            LeaveDays = leaveDays,
            Reason = leave.Reason,
            Status = leave.Status.ToString(),
            ReviewedByUserId = leave.ReviewedByUserId,
            ReviewedByName = leave.ReviewedByUser?.FullName,
            ReviewedAt = leave.ReviewedAt,
            ReviewerNotes = leave.ReviewerNotes,
            CreatedAt = leave.CreatedAt,
            UpdatedAt = leave.UpdatedAt
        };
    }
}
