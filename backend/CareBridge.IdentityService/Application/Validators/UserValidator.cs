using System.Text.RegularExpressions;
using CareBridge.IdentityService.Application.DTOs.Identity;
using CareBridge.Shared.Exceptions;
using CareBridge.IdentityService.Domain.Enums;

namespace CareBridge.IdentityService.Application.Validators;

public static partial class UserValidator
{
    public static void ValidateCreate(CreateUserDto dto)
    {
        var errors = new Dictionary<string, string[]>();

        if (!UsernameRegex().IsMatch(dto.Username.Trim()))
        {
            errors["Username"] = ["Username may only contain letters, numbers, dots, underscores, or hyphens."];
        }

        ValidatePasswordStrength(dto.Password, "Password", errors);

        if (!Enum.IsDefined(typeof(UserRole), dto.Role))
        {
            errors["Role"] = ["Selected role is not valid."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("User validation failed.", errors);
        }
    }

    public static void ValidateUpdate(UpdateUserDto dto)
    {
        var errors = new Dictionary<string, string[]>();

        if (!Enum.IsDefined(typeof(UserRole), dto.Role))
        {
            errors["Role"] = ["Selected role is not valid."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("User update validation failed.", errors);
        }
    }

    public static void ValidateResetPassword(ResetUserPasswordDto dto)
    {
        var errors = new Dictionary<string, string[]>();
        ValidatePasswordStrength(dto.NewPassword, "NewPassword", errors);

        if (errors.Count > 0)
        {
            throw new ValidationException("Password validation failed.", errors);
        }
    }

    private static void ValidatePasswordStrength(string password, string fieldName, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            errors[fieldName] = ["Password must be at least 6 characters long."];
            return;
        }

        var hasUpper = password.Any(char.IsUpper);
        var hasLower = password.Any(char.IsLower);
        var hasDigit = password.Any(char.IsDigit);

        if (!hasUpper || !hasLower || !hasDigit)
        {
            errors[fieldName] = ["Password must contain at least one uppercase letter, one lowercase letter, and one digit."];
        }
    }

    [GeneratedRegex(@"^[a-zA-Z0-9._-]+$")]
    private static partial Regex UsernameRegex();
}
