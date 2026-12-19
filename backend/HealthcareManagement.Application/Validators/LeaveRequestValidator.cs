using HealthcareManagement.Application.DTOs.Leave;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Validators;

public static class LeaveRequestValidator
{
    public static void ValidateCreateRequest(CreateLeaveRequestDto dto)
    {
        var errors = new Dictionary<string, string[]>();

        if (!Enum.IsDefined(typeof(LeaveType), dto.LeaveType))
        {
            errors["LeaveType"] = ["Invalid leave type. Allowed values: Sick, Casual, Earned, Unpaid."];
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (dto.FromDate < today.AddYears(-1) || dto.FromDate > today.AddYears(1))
        {
            errors["FromDate"] = ["Start date must be within one year of the current date."];
        }

        if (dto.ToDate < dto.FromDate)
        {
            errors["ToDate"] = ["End date cannot be earlier than start date."];
        }
        else if (dto.ToDate.DayNumber - dto.FromDate.DayNumber > 60)
        {
            errors["ToDate"] = ["Single leave request cannot span more than 60 calendar days."];
        }

        if (string.IsNullOrWhiteSpace(dto.Reason))
        {
            errors["Reason"] = ["Reason is required."];
        }
        else if (dto.Reason.Trim().Length < 5)
        {
            errors["Reason"] = ["Reason must be at least 5 characters."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Leave request validation failed.", errors);
        }
    }

    public static List<DateOnly> GetEligibleWorkingDates(
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlyCollection<DateOnly> holidayDates)
    {
        var holidays = holidayDates.ToHashSet();
        var eligible = new List<DateOnly>();

        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            if (date.DayOfWeek == DayOfWeek.Sunday)
            {
                continue;
            }

            if (holidays.Contains(date))
            {
                continue;
            }

            eligible.Add(date);
        }

        return eligible;
    }
}
