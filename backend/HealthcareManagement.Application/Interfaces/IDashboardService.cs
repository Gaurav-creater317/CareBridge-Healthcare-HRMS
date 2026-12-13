using HealthcareManagement.Application.DTOs.Dashboard;

namespace HealthcareManagement.Application.Interfaces;

public interface IDashboardService
{
    Task<FrontDeskDashboardDto> GetFrontDeskDashboardAsync(CancellationToken cancellationToken = default);
}
