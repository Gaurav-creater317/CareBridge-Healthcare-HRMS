using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Validators;

public static class AttendanceValidator
{
    public static void ValidateDateNotFuture(DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (date > today)
        {
            throw new ValidationException("Attendance validation failed.", new Dictionary<string, string[]>
            {
                ["Date"] = ["Attendance cannot be recorded for a future date."]
            });
        }

        if (date < today.AddYears(-5))
        {
            throw new ValidationException("Attendance validation failed.", new Dictionary<string, string[]>
            {
                ["Date"] = ["Attendance date cannot be more than 5 years in the past."]
            });
        }
    }

    public static bool IsValidCheckInForShift(EmployeeShift shift, TimeOnly checkInTime, out string errorMessage)
    {
        if (shift == EmployeeShift.Night)
        {
            var isNightWindow = checkInTime >= new TimeOnly(18, 0) || checkInTime <= new TimeOnly(1, 0);
            if (!isNightWindow)
            {
                errorMessage = "Night shift (9:00 PM - 6:00 AM) check-in must be between 06:00 PM and 01:00 AM.";
                return false;
            }
            errorMessage = string.Empty;
            return true;
        }

        if (checkInTime < new TimeOnly(6, 0) || checkInTime > new TimeOnly(16, 0))
        {
            errorMessage = "Day shift (9:00 AM - 6:00 PM) check-in must be between 06:00 AM and 04:00 PM.";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    public static bool IsValidCheckOutForShift(EmployeeShift shift, TimeOnly checkOutTime, out string errorMessage)
    {
        if (shift == EmployeeShift.Night)
        {
            var isNightOutWindow = checkOutTime >= new TimeOnly(19, 0) || checkOutTime <= new TimeOnly(10, 0);
            if (!isNightOutWindow)
            {
                errorMessage = "Night shift (9:00 PM - 6:00 AM) check-out must be between 07:00 PM and 10:00 AM.";
                return false;
            }
            errorMessage = string.Empty;
            return true;
        }

        if (checkOutTime < new TimeOnly(9, 0) || checkOutTime > new TimeOnly(23, 0))
        {
            errorMessage = "Day shift (9:00 AM - 6:00 PM) check-out must be between 09:00 AM and 11:00 PM.";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    public static bool IsValidShiftTimeRange(
        EmployeeShift shift,
        TimeOnly checkInTime,
        TimeOnly checkOutTime,
        out string errorMessage)
    {
        if (checkOutTime == checkInTime)
        {
            errorMessage = "Check-out time must be later than check-in time.";
            return false;
        }

        if (checkOutTime > checkInTime)
        {
            if (shift == EmployeeShift.Night &&
                (checkOutTime.ToTimeSpan() - checkInTime.ToTimeSpan()).TotalHours > 16.0)
            {
                errorMessage = "Check-out time must be later than check-in time (night shift overnight limit is 16 hours).";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        if (shift == EmployeeShift.Night)
        {
            var overnightDuration = TimeSpan.FromHours(24) - checkInTime.ToTimeSpan() + checkOutTime.ToTimeSpan();
            if (overnightDuration.TotalHours <= 16.0)
            {
                errorMessage = string.Empty;
                return true;
            }

            errorMessage = "Check-out time must be later than check-in time (night shift overnight limit is 16 hours).";
            return false;
        }

        errorMessage = "Check-out time must be later than check-in time.";
        return false;
    }

    public static void ValidateStatusAndTimes(
        AttendanceStatus status,
        TimeOnly? checkInTime,
        TimeOnly? checkOutTime,
        EmployeeShift shift = EmployeeShift.Day)
    {
        var errors = new Dictionary<string, string[]>();

        if (!Enum.IsDefined(typeof(AttendanceStatus), status))
        {
            errors["Status"] = ["Invalid attendance status."];
        }

        if (status is AttendanceStatus.Absent or AttendanceStatus.PaidLeave)
        {
            if (checkInTime.HasValue || checkOutTime.HasValue)
            {
                errors["CheckInTime"] = ["Check-in and check-out times cannot be set when status is Absent or PaidLeave."];
            }
        }
        else
        {
            if (checkInTime.HasValue && !IsValidCheckInForShift(shift, checkInTime.Value, out var checkInError))
            {
                errors["CheckInTime"] = [checkInError];
            }

            if (checkOutTime.HasValue && !checkInTime.HasValue)
            {
                errors["CheckOutTime"] = ["Check-out time cannot be provided without a check-in time."];
            }
            else if (checkOutTime.HasValue && !IsValidCheckOutForShift(shift, checkOutTime.Value, out var checkOutWindowError))
            {
                errors["CheckOutTime"] = [checkOutWindowError];
            }
            else if (checkInTime.HasValue && checkOutTime.HasValue &&
                !IsValidShiftTimeRange(shift, checkInTime.Value, checkOutTime.Value, out var rangeError))
            {
                errors["CheckOutTime"] = [rangeError];
            }
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Attendance validation failed.", errors);
        }
    }

    public static decimal CalculateWorkedHours(
        AttendanceStatus status,
        TimeOnly? checkInTime,
        TimeOnly? checkOutTime,
        EmployeeShift shift = EmployeeShift.Day)
    {
        if (status is AttendanceStatus.Absent or AttendanceStatus.PaidLeave)
        {
            return 0m;
        }

        if (checkInTime.HasValue && checkOutTime.HasValue)
        {
            if (checkOutTime.Value > checkInTime.Value)
            {
                var span = checkOutTime.Value.ToTimeSpan() - checkInTime.Value.ToTimeSpan();
                return Math.Round((decimal)span.TotalHours, 2);
            }

            if (shift == EmployeeShift.Night && checkOutTime.Value < checkInTime.Value)
            {
                var overnightSpan = TimeSpan.FromHours(24) - checkInTime.Value.ToTimeSpan() + checkOutTime.Value.ToTimeSpan();
                return Math.Round((decimal)overnightSpan.TotalHours, 2);
            }
        }

        return 0m;
    }

    public static bool CalculateIsLate(EmployeeShift shift, AttendanceStatus status, TimeOnly? checkInTime)
    {
        if (status is AttendanceStatus.Absent or AttendanceStatus.PaidLeave || !checkInTime.HasValue)
        {
            return false;
        }

        if (shift == EmployeeShift.Night)
        {
            if (checkInTime.Value <= new TimeOnly(1, 0))
            {
                return true;
            }
            return checkInTime.Value > new TimeOnly(21, 15);
        }

        return checkInTime.Value > new TimeOnly(9, 15);
    }
}
