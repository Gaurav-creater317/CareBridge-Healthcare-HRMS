using CareBridge.HrmsService.Application.DTOs.Dashboard;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface IHrmsDashboardService
{
    Task<HrmsDashboardSummaryDto> GetSummaryAsync(DateOnly? date = null, CancellationToken cancellationToken = default);
}
