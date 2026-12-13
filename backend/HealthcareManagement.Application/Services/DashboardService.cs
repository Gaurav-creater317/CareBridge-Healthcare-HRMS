using HealthcareManagement.Application.DTOs.Dashboard;
using HealthcareManagement.Application.Interfaces;

namespace HealthcareManagement.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IPatientRepository _patientRepository;
    private readonly IPreAuthorizationRepository _preAuthorizationRepository;

    public DashboardService(
        IPatientRepository patientRepository,
        IPreAuthorizationRepository preAuthorizationRepository)
    {
        _patientRepository = patientRepository;
        _preAuthorizationRepository = preAuthorizationRepository;
    }

    public async Task<FrontDeskDashboardDto> GetFrontDeskDashboardAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var weekStart = today.AddDays(-6);

        var totalPatients = await _patientRepository.GetTotalCountAsync(cancellationToken);
        var todaysRegistrations = await _patientRepository.GetCountRegisteredOnDateAsync(today, cancellationToken);
        var pendingPreAuths = await _preAuthorizationRepository.GetPendingCountAsync(cancellationToken);
        var totalPreAuths = await _preAuthorizationRepository.GetTotalCountAsync(cancellationToken);
        var recentPatients = await _patientRepository.GetRecentPatientsAsync(5, cancellationToken);
        var dailyCounts = await _patientRepository.GetDailyRegistrationCountsAsync(weekStart, today, cancellationToken);

        var weeklyStats = new List<DailyRegistrationStatDto>();
        for (var date = weekStart; date <= today; date = date.AddDays(1))
        {
            dailyCounts.TryGetValue(date, out var count);
            weeklyStats.Add(new DailyRegistrationStatDto
            {
                DateLabel = date.ToString("MMM dd"),
                Count = count
            });
        }

        return new FrontDeskDashboardDto
        {
            TotalRegisteredPatients = totalPatients,
            TodaysRegistrations = todaysRegistrations,
            PendingPreAuthorizations = pendingPreAuths,
            TotalPreAuthorizations = totalPreAuths,
            RecentPatients = recentPatients.Select(p => new RecentPatientDto
            {
                Id = p.Id,
                PatientCode = p.PatientCode,
                FullName = $"{p.FirstName} {p.LastName}".Trim(),
                Gender = p.Gender.ToString(),
                Age = p.CalculateAge(),
                PhoneNumber = p.PhoneNumber,
                Email = p.Email,
                CreatedAt = p.CreatedAt
            }).ToList(),
            WeeklyRegistrations = weeklyStats
        };
    }
}
