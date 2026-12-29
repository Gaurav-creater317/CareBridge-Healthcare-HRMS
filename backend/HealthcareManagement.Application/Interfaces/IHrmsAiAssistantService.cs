using HealthcareManagement.Application.DTOs.Dashboard;

namespace HealthcareManagement.Application.Interfaces;

public interface IHrmsAiAssistantService
{
    Task<HrmsAiInsightsResponseDto> AnalyzeDashboardAsync(
        HrmsAiInsightsRequestDto request,
        CancellationToken cancellationToken = default);
}
