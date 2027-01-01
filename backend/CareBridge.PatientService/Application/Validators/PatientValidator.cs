using System.Text.RegularExpressions;
using CareBridge.PatientService.Application.DTOs;
using CareBridge.Shared.Exceptions;

namespace CareBridge.PatientService.Application.Validators;

public static partial class PatientValidator
{
    private static readonly HashSet<string> AllowedBloodGroups = new(StringComparer.OrdinalIgnoreCase)
    {
        "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"
    };

    public static void Validate(CreatePatientDto dto)
    {
        var errors = new Dictionary<string, string[]>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (dto.DateOfBirth > today)
        {
            errors["DateOfBirth"] = ["Date of birth cannot be in the future."];
        }
        else if (dto.DateOfBirth < today.AddYears(-150))
        {
            errors["DateOfBirth"] = ["Date of birth cannot be more than 150 years ago."];
        }

        if (!IsValidPhoneDigits(dto.PhoneNumber))
        {
            errors["PhoneNumber"] = ["Phone number must contain between 7 and 15 digits."];
        }

        if (!IsValidPhoneDigits(dto.EmergencyContactNumber))
        {
            errors["EmergencyContactNumber"] = ["Emergency contact number must contain between 7 and 15 digits."];
        }

        if (!string.IsNullOrWhiteSpace(dto.BloodGroup) && !AllowedBloodGroups.Contains(dto.BloodGroup.Trim()))
        {
            errors["BloodGroup"] = ["Blood group must be one of: A+, A-, B+, B-, AB+, AB-, O+, O-."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Patient validation failed.", errors);
        }
    }

    public static void ValidateMyProfileUpdate(UpdateMyPatientProfileDto dto)
    {
        var errors = new Dictionary<string, string[]>();

        if (!IsValidPhoneDigits(dto.PhoneNumber))
        {
            errors["PhoneNumber"] = ["Phone number must contain between 7 and 15 digits."];
        }

        if (!IsValidPhoneDigits(dto.EmergencyContactNumber))
        {
            errors["EmergencyContactNumber"] = ["Emergency contact number must contain between 7 and 15 digits."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Profile update validation failed.", errors);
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
