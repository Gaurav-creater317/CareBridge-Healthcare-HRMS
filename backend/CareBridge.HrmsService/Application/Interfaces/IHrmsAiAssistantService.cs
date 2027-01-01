using CareBridge.HrmsService.Application.DTOs.Dashboard;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface IHrmsAiAssistantService
{
    Task<HrmsAiInsightsResponseDto> AnalyzeDashboardAsync(
        HrmsAiInsightsRequestDto request,
        CancellationToken cancellationToken = default);
}
