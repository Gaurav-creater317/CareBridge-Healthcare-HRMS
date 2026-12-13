using HealthcareManagement.Application.DTOs.PreAuthorization;
using HealthcareManagement.Application.Exceptions;

namespace HealthcareManagement.Application.Validators;

public static class PreAuthorizationValidator
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".txt"
    };

    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB
    private const int MaxFileCount = 5;

    public static void Validate(CreatePreAuthorizationDto dto, IReadOnlyCollection<UploadedFileDto>? documents)
    {
        var errors = new Dictionary<string, string[]>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (dto.EstimatedCost <= 0)
        {
            errors["EstimatedCost"] = ["Estimated cost must be greater than zero."];
        }

        if (dto.RequestDate < today.AddYears(-1) || dto.RequestDate > today.AddYears(1))
        {
            errors["RequestDate"] = ["Request date must be within one year of today."];
        }

        if (documents is { Count: > 0 })
        {
            if (documents.Count > MaxFileCount)
            {
                errors["Documents"] = [$"You can upload at most {MaxFileCount} supporting documents."];
            }
            else
            {
                foreach (var file in documents)
                {
                    var ext = Path.GetExtension(file.FileName);
                    if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
                    {
                        errors["Documents"] = ["Unsupported file type. Allowed types: .pdf, .png, .jpg, .jpeg, .txt."];
                        break;
                    }

                    if (file.Length <= 0 || file.Length > MaxFileSizeBytes)
                    {
                        errors["Documents"] = ["Each supporting document must be between 1 byte and 5 MB."];
                        break;
                    }
                }
            }
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Pre-authorization validation failed.", errors);
        }
    }
}
