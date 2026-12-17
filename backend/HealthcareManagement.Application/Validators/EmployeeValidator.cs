using System.Text.RegularExpressions;
using HealthcareManagement.Application.DTOs.Employee;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Validators;

public static partial class EmployeeValidator
{
    public static void Validate(CreateEmployeeDto dto)
    {
        var errors = new Dictionary<string, string[]>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (dto.DateOfJoining > today.AddYears(1))
        {
            errors["DateOfJoining"] = ["Date of joining cannot be more than 1 year in the future."];
        }
        else if (dto.DateOfJoining < today.AddYears(-100))
        {
            errors["DateOfJoining"] = ["Date of joining cannot be more than 100 years ago."];
        }

        if (!IsValidPhoneDigits(dto.Phone))
        {
            errors["Phone"] = ["Phone number must contain between 7 and 15 digits."];
        }

        if (!Enum.IsDefined(typeof(EmployeeShift), dto.Shift))
        {
            errors["Shift"] = ["Shift must be Day or Night."];
        }

        if (!Enum.IsDefined(typeof(EmploymentStatus), dto.EmploymentStatus))
        {
            errors["EmploymentStatus"] = ["Employment status must be Active, Inactive, OnLeave, or Resigned."];
        }

        if (dto.MonthlyGrossSalary <= 0)
        {
            errors["MonthlyGrossSalary"] = ["Monthly gross salary must be greater than zero."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Employee validation failed.", errors);
        }
    }

    public static void ValidateStatus(EmploymentStatus status)
    {
        if (!Enum.IsDefined(typeof(EmploymentStatus), status))
        {
            throw new ValidationException("Employee status validation failed.", new Dictionary<string, string[]>
            {
                ["EmploymentStatus"] = ["Employment status must be Active, Inactive, OnLeave, or Resigned."]
            });
        }
    }

    private static bool IsValidPhoneDigits(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return false;
        }

        var digitsOnly = NonDigitRegex().Replace(phone, string.Empty);
        return digitsOnly.Length is >= 7 and <= 15;
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigitRegex();
}
