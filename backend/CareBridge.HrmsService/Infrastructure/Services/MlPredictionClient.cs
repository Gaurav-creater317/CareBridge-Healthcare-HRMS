using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CareBridge.HrmsService.Application.DTOs.Ml;
using CareBridge.HrmsService.Application.Interfaces;
using CareBridge.Shared.Exceptions;
using Microsoft.Extensions.Logging;

namespace CareBridge.HrmsService.Infrastructure.Services;

public class MlPredictionClient : IMlPredictionClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MlPredictionClient> _logger;

    public MlPredictionClient(HttpClient httpClient, ILogger<MlPredictionClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<MlModelMetricsDto?> GetModelMetricsAsync(CancellationToken cancellationToken = default)
    {
        return await GetSafeAsync<MlModelMetricsDto>("/model/metrics", cancellationToken);
    }

    public async Task<MlPredictionSummaryDto?> GetPredictionsSummaryAsync(CancellationToken cancellationToken = default)
    {
        return await GetSafeAsync<MlPredictionSummaryDto>("/predictions/summary", cancellationToken);
    }

    public async Task<MlPredictionListDto?> GetPredictionsAsync(
        string? department = null,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var query = string.IsNullOrWhiteSpace(department)
            ? $"/predictions?limit={limit}"
            : $"/predictions?department={Uri.EscapeDataString(department.Trim())}&limit={limit}";

        return await GetSafeAsync<MlPredictionListDto>(query, cancellationToken);
    }

    public async Task<MlPredictResponseDto> PredictAsync(
        MlPredictRequestDto request,
        CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.PostAsJsonAsync("/predict", request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "CareBridge ML Service unavailable during /predict request.");
            throw new ExternalServiceException(
                "Employee Absenteeism ML Service is currently offline or unreachable.",
                StatusCodes.Status503ServiceUnavailable);
        }

        if (response.StatusCode == HttpStatusCode.UnprocessableEntity || response.StatusCode == HttpStatusCode.BadRequest)
        {
            var rawError = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new ValidationException(ParseDetailMessage(rawError, "Invalid prediction input values."));
        }

        if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
        {
            throw new ExternalServiceException(
                "Trained ML model is not ready. Please run training in ml-service.",
                StatusCodes.Status503ServiceUnavailable);
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new ExternalServiceException(
                "Failed to retrieve absenteeism prediction from ML Service.",
                StatusCodes.Status502BadGateway);
        }

        var result = await response.Content.ReadFromJsonAsync<MlPredictResponseDto>(cancellationToken: cancellationToken);
        return result ?? throw new ExternalServiceException("Empty response from ML Service.", StatusCodes.Status502BadGateway);
    }

    private async Task<T?> GetSafeAsync<T>(string relativeUrl, CancellationToken cancellationToken) where T : class
    {
        try
        {
            using var response = await _httpClient.GetAsync(relativeUrl, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("ML Service returned status {StatusCode} for {Url}.", (int)response.StatusCode, relativeUrl);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Unable to contact CareBridge ML Service at {Url}.", relativeUrl);
            return null;
        }
    }

    private static string ParseDetailMessage(string rawJson, string fallback)
    {
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.TryGetProperty("detail", out var detail))
            {
                return detail.ValueKind == JsonValueKind.String ? detail.GetString() ?? fallback : fallback;
            }
        }
        catch
        {
        }
        return fallback;
    }
}
