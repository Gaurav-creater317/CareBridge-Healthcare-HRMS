using CareBridge.HrmsService.Application.DTOs.Ml;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface IMlPredictionClient
{
    Task<MlModelMetricsDto?> GetModelMetricsAsync(CancellationToken cancellationToken = default);
    Task<MlPredictionSummaryDto?> GetPredictionsSummaryAsync(CancellationToken cancellationToken = default);
    Task<MlPredictionListDto?> GetPredictionsAsync(string? department = null, int limit = 100, CancellationToken cancellationToken = default);
    Task<MlPredictResponseDto> PredictAsync(MlPredictRequestDto request, CancellationToken cancellationToken = default);
}

public interface IAbsenteeismPredictionAppService
{
    Task<MlOverviewResponseDto> GetOverviewAsync(string? department = null, CancellationToken cancellationToken = default);
    Task<MlPredictResponseDto> PredictAsync(MlPredictRequestDto request, CancellationToken cancellationToken = default);
    Task<HealthcareStaffingInsightDto> GetAggregatedStaffingInsightsAsync(CancellationToken cancellationToken = default);
}
