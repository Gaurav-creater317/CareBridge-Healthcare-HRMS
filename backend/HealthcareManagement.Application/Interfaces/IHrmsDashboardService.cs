using HealthcareManagement.Application.DTOs.Dashboard;

namespace HealthcareManagement.Application.Interfaces;

public interface IHrmsDashboardService
{
    Task<HrmsDashboardSummaryDto> GetSummaryAsync(DateOnly? date = null, CancellationToken cancellationToken = default);
}
