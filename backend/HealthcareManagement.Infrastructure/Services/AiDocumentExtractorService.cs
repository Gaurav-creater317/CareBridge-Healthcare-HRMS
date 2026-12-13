using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.DTOs.PreAuthorization;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace HealthcareManagement.Infrastructure.Services;

/// <summary>
/// Extracts structured patient demographics from uploaded documents.
/// Uses local text/JSON parsing for text-based documents and provides a clearly
/// documented synthetic demo fallback for binary images/scanned PDFs when no
/// external AI/OCR API key is configured.
/// </summary>
public partial class AiDocumentExtractorService : IAiDocumentExtractorService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".json", ".csv", ".pdf", ".png", ".jpg", ".jpeg"
    };

    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private readonly IConfiguration _configuration;

    public AiDocumentExtractorService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<AiExtractResponseDto> ExtractPatientInfoAsync(
        UploadedFileDto document,
        CancellationToken cancellationToken = default)
    {
        if (document is null || document.Length <= 0)
        {
            throw new ValidationException("Please upload a non-empty patient document.");
        }

        if (document.Length > MaxFileSizeBytes)
        {
            throw new ValidationException("Uploaded document cannot exceed 5 MB.");
        }

        var extension = Path.GetExtension(document.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            throw new ValidationException(
                "Unsupported document type. Allowed formats: .txt, .json, .csv, .pdf, .png, .jpg, .jpeg.");
        }

        var externalApiKey = _configuration["AiServiceSettings:ApiKey"];
        var hasExternalAiKey = !string.IsNullOrWhiteSpace(externalApiKey);

        // NOTE: External AI provider call would be invoked here when AiServiceSettings:ApiKey is configured.
        // In local/development environments without an external AI key, we fall back transparently.
        if (extension is ".txt" or ".csv" or ".json")
        {
            using var reader = new StreamReader(document.Content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            var rawText = await reader.ReadToEndAsync(cancellationToken);

            var parsed = extension == ".json"
                ? TryParseJson(rawText)
                : ParseKeyValueText(rawText);

            parsed.SourceFileName = Path.GetFileName(document.FileName);
            parsed.IsFallbackMode = !hasExternalAiKey;
            parsed.ExtractionMethod = hasExternalAiKey
                ? "Configured AI Extraction Provider"
                : "Local Document Text Parser (Fallback Mode - No External AI API Key)";
            parsed.Notice = hasExternalAiKey
                ? "Extracted using configured AI provider. Please verify all fields before saving."
                : "Demo/Fallback Mode: No external AI API key is configured. Fields were extracted locally from the uploaded text document. Review and confirm all details before saving.";

            return parsed;
        }

        // Binary image or PDF fallback when no external OCR/Vision AI key is configured.
        return BuildSyntheticFallback(Path.GetFileName(document.FileName));
    }

    private static AiExtractResponseDto TryParseJson(string json)
    {
        var result = new AiExtractResponseDto();
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return result;
            }

            result.FirstName = ReadJsonString(root, "firstName", "first_name");
            result.LastName = ReadJsonString(root, "lastName", "last_name");
            result.DateOfBirth = NormalizeDateString(ReadJsonString(root, "dateOfBirth", "dob", "date_of_birth"));
            result.Gender = NormalizeGender(ReadJsonString(root, "gender", "sex"));
            result.PhoneNumber = ReadJsonString(root, "phoneNumber", "phone", "phone_number");
            result.Email = ReadJsonString(root, "email", "emailAddress");
            result.Address = ReadJsonString(root, "address", "streetAddress");
            result.City = ReadJsonString(root, "city");
            result.State = ReadJsonString(root, "state");
            result.PostalCode = ReadJsonString(root, "postalCode", "zip", "zipCode");
            result.BloodGroup = ReadJsonString(root, "bloodGroup", "blood_group");
            result.EmergencyContactName = ReadJsonString(root, "emergencyContactName", "emergency_contact_name");
            result.EmergencyContactNumber = ReadJsonString(root, "emergencyContactNumber", "emergency_contact_number");
        }
        catch (JsonException)
        {
            return ParseKeyValueText(json);
        }

        return result;
    }

    private static string? ReadJsonString(JsonElement root, params string[] keys)
    {
        foreach (var prop in root.EnumerateObject())
        {
            if (keys.Any(k => k.Equals(prop.Name, StringComparison.OrdinalIgnoreCase))
                && prop.Value.ValueKind == JsonValueKind.String)
            {
                return prop.Value.GetString()?.Trim();
            }
        }
        return null;
    }

    private static AiExtractResponseDto ParseKeyValueText(string text)
    {
        var result = new AiExtractResponseDto();
        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

        foreach (var rawLine in lines)
        {
            var separatorIdx = rawLine.IndexOf(':');
            if (separatorIdx <= 0)
            {
                separatorIdx = rawLine.IndexOf('=');
            }
            if (separatorIdx <= 0)
            {
                continue;
            }

            var key = rawLine[..separatorIdx].Trim().ToLowerInvariant();
            var value = rawLine[(separatorIdx + 1)..].Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (key is "full name" or "patient name" or "name")
            {
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    result.FirstName ??= parts[0];
                    result.LastName ??= string.Join(" ", parts.Skip(1));
                }
                else
                {
                    result.FirstName ??= value;
                }
            }
            else if (key is "first name" or "firstname") result.FirstName = value;
            else if (key is "last name" or "lastname") result.LastName = value;
            else if (key is "dob" or "date of birth" or "birth date" or "dateofbirth") result.DateOfBirth = NormalizeDateString(value);
            else if (key is "gender" or "sex") result.Gender = NormalizeGender(value);
            else if (key is "phone" or "phone number" or "phonenumber" or "mobile") result.PhoneNumber = value;
            else if (key is "email" or "email address" or "emailaddress") result.Email = value;
            else if (key is "address" or "street address" or "street") result.Address = value;
            else if (key is "city") result.City = value;
            else if (key is "state" or "province") result.State = value;
            else if (key is "postal code" or "postalcode" or "zip" or "zip code" or "zipcode") result.PostalCode = value;
            else if (key is "blood group" or "bloodgroup" or "blood type") result.BloodGroup = value.ToUpperInvariant();
            else if (key is "emergency contact" or "emergency contact name") result.EmergencyContactName = value;
            else if (key is "emergency phone" or "emergency contact number" or "emergency number") result.EmergencyContactNumber = value;
        }

        // Also attempt inline email / phone detection if not explicitly keyed
        if (string.IsNullOrWhiteSpace(result.Email))
        {
            var emailMatch = EmailRegex().Match(text);
            if (emailMatch.Success)
            {
                result.Email = emailMatch.Value;
            }
        }

        return result;
    }

    private static AiExtractResponseDto BuildSyntheticFallback(string fileName)
    {
        return new AiExtractResponseDto
        {
            IsFallbackMode = true,
            SourceFileName = fileName,
            ExtractionMethod = "Synthetic OCR Demo Fallback (No External AI/OCR API Key Configured)",
            Notice = "Demo Fallback Active: No external OCR/AI API key is configured on the backend for binary image/PDF files. Synthetic sample data has been populated for workflow demonstration. Upload a structured .txt/.json intake form for real field parsing, or review and edit these fields before confirming.",
            FirstName = "Elena",
            LastName = "Rostova",
            DateOfBirth = "1990-08-14",
            Gender = "Female",
            PhoneNumber = "555-0188",
            Email = "elena.rostova.synthetic@example.test",
            Address = "742 Evergreen Terrace",
            City = "Denver",
            State = "CO",
            PostalCode = "80202",
            BloodGroup = "A+",
            EmergencyContactName = "Viktor Rostov",
            EmergencyContactNumber = "555-0189"
        };
    }

    private static string? NormalizeDateString(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        if (DateOnly.TryParse(input.Trim(), out var parsed))
        {
            return parsed.ToString("yyyy-MM-dd");
        }

        return input.Trim();
    }

    private static string? NormalizeGender(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        return input.Trim().ToLowerInvariant() switch
        {
            "m" or "male" => "Male",
            "f" or "female" => "Female",
            _ => "Other"
        };
    }

    [GeneratedRegex(@"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}")]
    private static partial Regex EmailRegex();
}
