using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.DTOs.PreAuthorization;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HealthcareManagement.Infrastructure.Services;

public partial class AiDocumentExtractorService : IAiDocumentExtractorService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".json", ".csv", ".pdf", ".png", ".jpg", ".jpeg"
    };

    private static readonly string[] PreferredVisionModels =
    [
        "qwen/qwen3.8-27b",
        "meta-llama/llama-4-scout-17b-16e-instruct",
        "meta-llama/llama-4-maverick-17b-128e-instruct"
    ];

    private static readonly string[] PreferredTextModels =
    [
        "qwen/qwen3.8-27b",
        "openai/gpt-oss-120b",
        "llama-3.3-70b-versatile",
        "llama-3.1-8b-instant",
        "openai/gpt-oss-20b"
    ];

    private const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly IPatientRepository _patientRepository;
    private readonly ILogger<AiDocumentExtractorService> _logger;

    public AiDocumentExtractorService(
        HttpClient httpClient,
        IConfiguration configuration,
        IPatientRepository patientRepository,
        ILogger<AiDocumentExtractorService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _patientRepository = patientRepository;
        _logger = logger;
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

        var safeFileName = Path.GetFileName(document.FileName);
        var extension = Path.GetExtension(safeFileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            throw new ValidationException(
                "Unsupported document type. Allowed formats: .txt, .json, .csv, .pdf, .png, .jpg, .jpeg.");
        }

        var steps = new List<string>
        {
            $"1. Document Inspection: Accepted '{safeFileName}' ({Math.Max(1, document.Length / 1024)} KB)."
        };

        var apiKey = ResolveGroqApiKey();
        AiExtractResponseDto result;

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            result = await ExtractWithGroqAgentAsync(document, safeFileName, extension, apiKey, steps, cancellationToken);
        }
        else
        {
            result = await ExtractWithLocalFallbackAsync(document, safeFileName, extension, steps, cancellationToken);
        }

        NormalizeExtractedFields(result);
        result.MissingFields = FindMissingRequiredFields(result);
        steps.Add(result.MissingFields.Count == 0
            ? "3. Normalization & Validation: All required demographic fields were extracted and formatted."
            : $"3. Normalization & Validation: Missing or unreadable fields flagged ({string.Join(", ", result.MissingFields)}).");

        await RunDuplicateCheckToolAsync(result, steps, cancellationToken);

        result.SourceFileName = safeFileName;
        result.AgentSteps = steps;
        return result;
    }

    private string? ResolveGroqApiKey()
    {
        var configuredKey = _configuration["AiServiceSettings:ApiKey"];
        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            return configuredKey.Trim();
        }

        var envKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
        return string.IsNullOrWhiteSpace(envKey) ? null : envKey.Trim();
    }

    private async Task<AiExtractResponseDto> ExtractWithGroqAgentAsync(
        UploadedFileDto document,
        string safeFileName,
        string extension,
        string apiKey,
        List<string> steps,
        CancellationToken cancellationToken)
    {
        var baseUrl = (_configuration["AiServiceSettings:BaseUrl"] ?? "https://api.groq.com/openai/v1").TrimEnd('/');
        var isImage = extension is ".png" or ".jpg" or ".jpeg";
        var configuredModel = isImage
            ? (_configuration["AiServiceSettings:VisionModel"] ?? "qwen/qwen3.8-27b")
            : (_configuration["AiServiceSettings:TextModel"] ?? "qwen/qwen3.8-27b");

        var systemPrompt = """
            You are a Healthcare Front Desk Patient Intake AI Agent.
            Extract patient demographic fields from the provided document and return ONLY a valid JSON object with these exact camelCase keys:
            {
              "firstName": string or null,
              "lastName": string or null,
              "dateOfBirth": "YYYY-MM-DD" or null,
              "gender": "Male" | "Female" | "Other" or null,
              "phoneNumber": string or null,
              "email": string or null,
              "address": string or null,
              "city": string or null,
              "state": string or null,
              "postalCode": string or null,
              "bloodGroup": "A+" | "A-" | "B+" | "B-" | "AB+" | "AB-" | "O+" | "O-" or null,
              "emergencyContactName": string or null,
              "emergencyContactNumber": string or null,
              "agentSummary": short 1-sentence summary of what was found
            }
            Rules:
            - Do not invent or guess values that are not present in the document; use null if missing.
            - Convert any date of birth into YYYY-MM-DD format when possible.
            - Split a full name into firstName and lastName.
            """;

        string? base64Image = null;
        string? mimeType = null;
        string? extractedText = null;

        if (isImage)
        {
            using var ms = new MemoryStream();
            if (document.Content.CanSeek)
            {
                document.Content.Position = 0;
            }
            await document.Content.CopyToAsync(ms, cancellationToken);
            base64Image = Convert.ToBase64String(ms.ToArray());
            mimeType = extension == ".png" ? "image/png" : "image/jpeg";
        }
        else
        {
            extractedText = await ReadDocumentTextAsync(document.Content, extension, cancellationToken);
            if (string.IsNullOrWhiteSpace(extractedText))
            {
                throw new ValidationException(
                    "Could not read plain text from this PDF. Please upload a PNG/JPG image for Groq Vision OCR or a structured .txt/.json/.csv document.");
            }
        }

        var modelUsed = configuredModel;
        var (response, responseJson) = await SendGroqChatRequestAsync(
            baseUrl, apiKey, modelUsed, systemPrompt, safeFileName, isImage, base64Image, mimeType, extractedText, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            response.Dispose();
            var discoveredModel = await DiscoverActiveGroqModelAsync(baseUrl, apiKey, isImage, modelUsed, cancellationToken);
            if (!string.IsNullOrWhiteSpace(discoveredModel))
            {
                modelUsed = discoveredModel;
                (response, responseJson) = await SendGroqChatRequestAsync(
                    baseUrl, apiKey, modelUsed, systemPrompt, safeFileName, isImage, base64Image, mimeType, extractedText, cancellationToken);
            }
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var groqErrorDetail = TryExtractGroqErrorMessage(responseJson);
                _logger.LogWarning("Groq AI API call failed with status code {StatusCode}", (int)response.StatusCode);
                throw new ValidationException(
                    string.IsNullOrWhiteSpace(groqErrorDetail)
                        ? $"Groq AI extraction failed (HTTP {(int)response.StatusCode}). Please verify your Groq API key and model configuration."
                        : $"Groq AI extraction failed (HTTP {(int)response.StatusCode}): {groqErrorDetail}");
            }
        }

        var contentText = ExtractGroqAssistantContent(responseJson);
        var parsed = ParseJsonIntoDto(contentText);

        parsed.IsFallbackMode = false;
        parsed.ExtractionMethod = $"Groq AI Agent ({modelUsed})";
        parsed.Notice = "Extracted using Groq AI Agent. Review any flagged fields and confirm before saving to SQL Server.";

        steps.Add($"2. Groq AI Extraction: Analyzed document using Groq model '{modelUsed}'.");
        return parsed;
    }

    private async Task<(HttpResponseMessage Response, string Body)> SendGroqChatRequestAsync(
        string baseUrl,
        string apiKey,
        string model,
        string systemPrompt,
        string safeFileName,
        bool isImage,
        string? base64Image,
        string? mimeType,
        string? extractedText,
        CancellationToken cancellationToken)
    {
        object requestPayload = isImage
            ? new
            {
                model,
                temperature = 0.1,
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new
                    {
                        role = "user",
                        content = new object[]
                        {
                            new
                            {
                                type = "text",
                                text = $"Extract all available patient demographic details from this uploaded intake image ({safeFileName})."
                            },
                            new
                            {
                                type = "image_url",
                                image_url = new { url = $"data:{mimeType};base64,{base64Image}" }
                            }
                        }
                    }
                }
            }
            : new
            {
                model,
                temperature = 0.1,
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new
                    {
                        role = "user",
                        content = $"Extract patient demographics from the following document ({safeFileName}):\n\n{extractedText}"
                    }
                }
            };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/chat/completions");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(requestPayload), Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return (response, body);
    }

    private async Task<string?> DiscoverActiveGroqModelAsync(
        string baseUrl,
        string apiKey,
        bool isImage,
        string failedModel,
        CancellationToken cancellationToken)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/models");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            using var resp = await _httpClient.SendAsync(req, cancellationToken);
            if (!resp.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await resp.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var dataArray) || dataArray.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var availableIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in dataArray.EnumerateArray())
            {
                if (item.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.String)
                {
                    var id = idProp.GetString();
                    if (!string.IsNullOrWhiteSpace(id) && !id.Equals(failedModel, StringComparison.OrdinalIgnoreCase))
                    {
                        availableIds.Add(id);
                    }
                }
            }

            var candidates = isImage ? PreferredVisionModels : PreferredTextModels;
            foreach (var preferred in candidates)
            {
                if (availableIds.Contains(preferred))
                {
                    return preferred;
                }
            }

            if (!isImage)
            {
                return availableIds.FirstOrDefault(id =>
                    !id.Contains("whisper", StringComparison.OrdinalIgnoreCase) &&
                    !id.Contains("tts", StringComparison.OrdinalIgnoreCase) &&
                    !id.Contains("guard", StringComparison.OrdinalIgnoreCase));
            }

            return availableIds.FirstOrDefault(id =>
                id.Contains("vision", StringComparison.OrdinalIgnoreCase) ||
                id.Contains("llama-4", StringComparison.OrdinalIgnoreCase) ||
                id.Contains("qwen3", StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return null;
        }
    }

    private static string? TryExtractGroqErrorMessage(string responseJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseJson);
            if (doc.RootElement.TryGetProperty("error", out var errorObj) &&
                errorObj.TryGetProperty("message", out var msgProp) &&
                msgProp.ValueKind == JsonValueKind.String)
            {
                return msgProp.GetString();
            }
        }
        catch
        {
            return null;
        }

        return null;
    }

    private static async Task<string> ReadDocumentTextAsync(Stream stream, string extension, CancellationToken cancellationToken)
    {
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        if (extension is ".txt" or ".csv" or ".json")
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            return await reader.ReadToEndAsync(cancellationToken);
        }

        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, cancellationToken);
        var asciiText = Encoding.Latin1.GetString(ms.ToArray());
        var textMatches = PdfTextRunRegex().Matches(asciiText)
            .Select(m => m.Value.Trim())
            .Where(s => s.Length >= 4);

        var joined = string.Join(" ", textMatches);
        return joined.Length >= 30 ? joined : string.Empty;
    }

    private static string ExtractGroqAssistantContent(string apiResponseJson)
    {
        using var doc = JsonDocument.Parse(apiResponseJson);
        var choices = doc.RootElement.GetProperty("choices");
        if (choices.GetArrayLength() == 0)
        {
            throw new ValidationException("Groq AI returned an empty response.");
        }

        var rawContent = choices[0].GetProperty("message").GetProperty("content").GetString() ?? "{}";
        rawContent = ThinkTagRegex().Replace(rawContent, string.Empty).Trim();

        if (rawContent.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = rawContent.IndexOf('\n');
            var lastFence = rawContent.LastIndexOf("```", StringComparison.Ordinal);
            if (firstNewline > 0 && lastFence > firstNewline)
            {
                rawContent = rawContent[(firstNewline + 1)..lastFence].Trim();
            }
        }

        var startBrace = rawContent.IndexOf('{');
        var endBrace = rawContent.LastIndexOf('}');
        if (startBrace >= 0 && endBrace > startBrace)
        {
            rawContent = rawContent[startBrace..(endBrace + 1)];
        }

        return rawContent;
    }

    private async Task<AiExtractResponseDto> ExtractWithLocalFallbackAsync(
        UploadedFileDto document,
        string safeFileName,
        string extension,
        List<string> steps,
        CancellationToken cancellationToken)
    {
        if (extension is ".txt" or ".csv" or ".json")
        {
            if (document.Content.CanSeek)
            {
                document.Content.Position = 0;
            }
            using var reader = new StreamReader(document.Content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            var rawText = await reader.ReadToEndAsync(cancellationToken);

            var parsed = extension == ".json"
                ? ParseJsonIntoDto(rawText)
                : ParseKeyValueText(rawText);

            parsed.IsFallbackMode = true;
            parsed.ExtractionMethod = "Local Document Parser (Fallback Mode - No Groq API Key)";
            parsed.Notice = "Fallback Mode: Configure AiServiceSettings:ApiKey (via User Secrets or GROQ_API_KEY) to enable live Groq AI extraction. Fields below were parsed locally from the uploaded text file.";
            parsed.AgentSummary ??= "Parsed structured key-value fields locally from uploaded text document.";

            steps.Add("2. Local Fallback Extraction: Parsed structured text locally because no Groq API key is configured.");
            return parsed;
        }

        steps.Add("2. Synthetic Fallback Extraction: Returned synthetic sample payload for binary file because no Groq API key is configured.");
        return new AiExtractResponseDto
        {
            IsFallbackMode = true,
            SourceFileName = safeFileName,
            ExtractionMethod = "Synthetic OCR Demo Fallback (No Groq API Key Configured)",
            Notice = "Demo Fallback Active: Configure AiServiceSettings:ApiKey (via User Secrets or GROQ_API_KEY) to enable Groq Vision OCR for images. Synthetic sample data is populated below for workflow review.",
            AgentSummary = "Populated synthetic sample demographics in demo fallback mode.",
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

    private async Task RunDuplicateCheckToolAsync(
        AiExtractResponseDto dto,
        List<string> steps,
        CancellationToken cancellationToken)
    {
        var hasEmail = !string.IsNullOrWhiteSpace(dto.Email);
        var hasIdentity = !string.IsNullOrWhiteSpace(dto.FirstName)
            && !string.IsNullOrWhiteSpace(dto.LastName)
            && DateOnly.TryParse(dto.DateOfBirth, out var parsedDob)
            && !string.IsNullOrWhiteSpace(dto.PhoneNumber);

        if (!hasEmail && !hasIdentity)
        {
            steps.Add("4. SQL Server Duplicate Check: Skipped (insufficient identity fields extracted yet).");
            return;
        }

        DateOnly.TryParse(dto.DateOfBirth, out parsedDob);
        var existing = await _patientRepository.FindDuplicateAsync(
            (dto.Email ?? string.Empty).Trim().ToLowerInvariant(),
            (dto.FirstName ?? string.Empty).Trim(),
            (dto.LastName ?? string.Empty).Trim(),
            parsedDob,
            (dto.PhoneNumber ?? string.Empty).Trim(),
            excludePatientId: null,
            cancellationToken);

        if (existing is not null)
        {
            dto.IsPotentialDuplicate = true;
            dto.DuplicateWarning = $"Potential duplicate found in SQL Server: {existing.FirstName} {existing.LastName} (Patient ID: {existing.PatientCode}). Verify before registering.";
            steps.Add($"4. SQL Server Duplicate Check: Match found against existing Patient ID {existing.PatientCode}.");
        }
        else
        {
            dto.IsPotentialDuplicate = false;
            steps.Add("4. SQL Server Duplicate Check: Verified against dbo.Patients — no duplicate patient found.");
        }
    }

    private static void NormalizeExtractedFields(AiExtractResponseDto dto)
    {
        dto.DateOfBirth = NormalizeDateString(dto.DateOfBirth);
        dto.Gender = NormalizeGender(dto.Gender);
        dto.BloodGroup = string.IsNullOrWhiteSpace(dto.BloodGroup) ? null : dto.BloodGroup.Trim().ToUpperInvariant();
        dto.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim().ToLowerInvariant();
    }

    private static List<string> FindMissingRequiredFields(AiExtractResponseDto dto)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(dto.FirstName)) missing.Add("First Name");
        if (string.IsNullOrWhiteSpace(dto.LastName)) missing.Add("Last Name");
        if (string.IsNullOrWhiteSpace(dto.DateOfBirth)) missing.Add("Date of Birth");
        if (string.IsNullOrWhiteSpace(dto.Gender)) missing.Add("Gender");
        if (string.IsNullOrWhiteSpace(dto.PhoneNumber)) missing.Add("Phone Number");
        if (string.IsNullOrWhiteSpace(dto.Email)) missing.Add("Email");
        if (string.IsNullOrWhiteSpace(dto.Address)) missing.Add("Address");
        if (string.IsNullOrWhiteSpace(dto.City)) missing.Add("City");
        if (string.IsNullOrWhiteSpace(dto.State)) missing.Add("State");
        if (string.IsNullOrWhiteSpace(dto.PostalCode)) missing.Add("Postal Code");
        if (string.IsNullOrWhiteSpace(dto.EmergencyContactName)) missing.Add("Emergency Contact Name");
        if (string.IsNullOrWhiteSpace(dto.EmergencyContactNumber)) missing.Add("Emergency Contact Number");
        return missing;
    }

    private static AiExtractResponseDto ParseJsonIntoDto(string json)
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
            result.AgentSummary = ReadJsonString(root, "agentSummary");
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

    [GeneratedRegex(@"[A-Za-z0-9@._:,/+\-\s]{4,}")]
    private static partial Regex PdfTextRunRegex();

    [GeneratedRegex(@"<think>[\s\S]*?</think>", RegexOptions.IgnoreCase)]
    private static partial Regex ThinkTagRegex();
}
