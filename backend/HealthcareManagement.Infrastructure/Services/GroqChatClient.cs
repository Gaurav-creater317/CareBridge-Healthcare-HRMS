using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using HealthcareManagement.Application.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HealthcareManagement.Infrastructure.Services;

public partial class GroqChatClient
{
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

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GroqChatClient> _logger;

    public GroqChatClient(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<GroqChatClient> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public string? ResolveApiKey()
    {
        var configuredKey = _configuration["AiServiceSettings:ApiKey"];
        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            return configuredKey.Trim();
        }

        var envKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
        return string.IsNullOrWhiteSpace(envKey) ? null : envKey.Trim();
    }

    public string GetConfiguredTextModel()
    {
        return _configuration["AiServiceSettings:TextModel"] ?? "qwen/qwen3.8-27b";
    }

    public string GetConfiguredVisionModel()
    {
        return _configuration["AiServiceSettings:VisionModel"] ?? "qwen/qwen3.8-27b";
    }

    public async Task<(string ContentJson, string ModelUsed)> SendJsonChatAsync(
        Func<string, object> buildPayload,
        bool isVision,
        string initialModel,
        string apiKey,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = (_configuration["AiServiceSettings:BaseUrl"] ?? "https://api.groq.com/openai/v1").TrimEnd('/');
        var modelUsed = initialModel;

        var (response, responseJson) = await SendRequestAsync(baseUrl, apiKey, buildPayload(modelUsed), cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            response.Dispose();
            var discoveredModel = await DiscoverActiveGroqModelAsync(baseUrl, apiKey, isVision, modelUsed, cancellationToken);
            if (!string.IsNullOrWhiteSpace(discoveredModel))
            {
                modelUsed = discoveredModel;
                (response, responseJson) = await SendRequestAsync(baseUrl, apiKey, buildPayload(modelUsed), cancellationToken);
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
                        ? $"Groq AI request failed (HTTP {(int)response.StatusCode}). Please verify your Groq API key and model configuration."
                        : $"Groq AI request failed (HTTP {(int)response.StatusCode}): {groqErrorDetail}");
            }
        }

        var contentText = ExtractGroqAssistantContent(responseJson);
        return (contentText, modelUsed);
    }

    private async Task<(HttpResponseMessage Response, string Body)> SendRequestAsync(
        string baseUrl,
        string apiKey,
        object payload,
        CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/chat/completions");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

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

    [GeneratedRegex(@"<think>[\s\S]*?</think>", RegexOptions.IgnoreCase)]
    private static partial Regex ThinkTagRegex();
}
