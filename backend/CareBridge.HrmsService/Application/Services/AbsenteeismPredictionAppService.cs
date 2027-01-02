using CareBridge.HrmsService.Application.DTOs.Ml;
using CareBridge.HrmsService.Application.Interfaces;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.Services;

public class AbsenteeismPredictionAppService : IAbsenteeismPredictionAppService
{
    private readonly IMlPredictionClient _mlClient;
    private readonly IHrmsDashboardRepository _dashboardRepository;

    public AbsenteeismPredictionAppService(
        IMlPredictionClient mlClient,
        IHrmsDashboardRepository dashboardRepository)
    {
        _mlClient = mlClient;
        _dashboardRepository = dashboardRepository;
    }

    public async Task<MlOverviewResponseDto> GetOverviewAsync(
        string? department = null,
        CancellationToken cancellationToken = default)
    {
        var actualContext = await BuildActualAttendanceContextAsync(cancellationToken);

        var metricsTask = _mlClient.GetModelMetricsAsync(cancellationToken);
        var summaryTask = _mlClient.GetPredictionsSummaryAsync(cancellationToken);
        var predictionsTask = _mlClient.GetPredictionsAsync(department, 100, cancellationToken);

        await Task.WhenAll(metricsTask, summaryTask, predictionsTask);

        var metrics = await metricsTask;
        var summary = await summaryTask;
        var predictions = await predictionsTask;

        if (metrics is null || summary is null || predictions is null)
        {
            return new MlOverviewResponseDto
            {
                ServiceAvailable = false,
                StatusMessage = "Python ML Service (port 5107) is currently offline or model artifacts are missing. Actual SQL Server attendance figures remain shown below.",
                DataSourceNote = "ML predictions require the FastAPI service; actual attendance counts come from SQL Server dbo.AttendanceRecords.",
                ActualAttendanceContext = actualContext
            };
        }

        return new MlOverviewResponseDto
        {
            ServiceAvailable = true,
            StatusMessage = "Connected to Python FastAPI Random Forest Absenteeism Prediction service.",
            DataSourceNote = "ML metrics and risk classifications are evaluated on synthetic historical attendance data and kept distinct from actual SQL Server AttendanceRecords.",
            Metrics = metrics,
            Summary = summary,
            Predictions = predictions.Predictions,
            ActualAttendanceContext = actualContext
        };
    }

    public Task<MlPredictResponseDto> PredictAsync(
        MlPredictRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return _mlClient.PredictAsync(request, cancellationToken);
    }

    public async Task<HealthcareStaffingInsightDto> GetAggregatedStaffingInsightsAsync(
        CancellationToken cancellationToken = default)
    {
        var actualContext = await BuildActualAttendanceContextAsync(cancellationToken);
        var summary = await _mlClient.GetPredictionsSummaryAsync(cancellationToken);

        if (summary is null)
        {
            return new HealthcareStaffingInsightDto
            {
                ServiceAvailable = false,
                StatusMessage = "ML Staffing Insights are temporarily unavailable because ml-service (:5107) is not running.",
                DataOriginNote = "Live SQL Server staffing counts are shown without ML risk estimates.",
                OverallRiskLevel = "Unknown",
                BusinessDate = actualContext.BusinessDate,
                ActualActiveEmployees = actualContext.ActiveEmployees,
                ActualPresentToday = actualContext.PresentToday,
                ActualAbsentOrLeaveToday = actualContext.AbsentToday + actualContext.OnLeaveToday
            };
        }

        var overallRisk = summary.HighRiskRatePercent >= 40.0
            ? "High"
            : summary.HighRiskRatePercent >= 25.0
                ? "Moderate"
                : "Low";

        return new HealthcareStaffingInsightDto
        {
            ServiceAvailable = true,
            StatusMessage = "Aggregated operational staffing risk insights active.",
            DataOriginNote = "Aggregated department-level ML absenteeism predictions only; no individual employee personal details are exposed to Healthcare.",
            OverallRiskLevel = overallRisk,
            TotalEvaluatedStaff = summary.TotalEvaluated,
            PredictedHighRiskCount = summary.HighRiskCount,
            PredictedHighRiskRatePercent = summary.HighRiskRatePercent,
            PotentialShortageDepartments = summary.PotentialShortageDepartments,
            Departments = summary.DepartmentBreakdown
                .Select(d => new DepartmentStaffingRiskDto
                {
                    Department = d.Department,
                    TotalEmployees = d.TotalEmployees,
                    HighRiskCount = d.HighRiskCount,
                    HighRiskPercentage = d.HighRiskPercentage,
                    StaffingRiskLevel = d.StaffingRiskLevel
                })
                .ToList(),
            BusinessDate = actualContext.BusinessDate,
            ActualActiveEmployees = actualContext.ActiveEmployees,
            ActualPresentToday = actualContext.PresentToday,
            ActualAbsentOrLeaveToday = actualContext.AbsentToday + actualContext.OnLeaveToday
        };
    }

    private async Task<ActualSqlAttendanceContextDto> BuildActualAttendanceContextAsync(CancellationToken cancellationToken)
    {
        var businessDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var employees = await _dashboardRepository.GetEmployeesWithDepartmentAsync(cancellationToken);
        var activeEmployees = employees.Where(e => e.EmploymentStatus == EmploymentStatus.Active).ToList();
        var activeIds = activeEmployees.Select(e => e.Id).ToHashSet();

        var records = await _dashboardRepository.GetAttendanceForDateAsync(businessDate, cancellationToken);
        var activeRecords = records.Where(r => activeIds.Contains(r.EmployeeId)).ToList();

        var presentCount = activeRecords.Count(r => r.Status is AttendanceStatus.Present or AttendanceStatus.HalfDay);
        var lateCount = activeRecords.Count(r => r.IsLate);
        var absentCount = activeRecords.Count(r => r.Status == AttendanceStatus.Absent);
        var leaveCount = activeRecords.Count(r => r.Status == AttendanceStatus.PaidLeave);
        var markedCount = activeRecords.Select(r => r.EmployeeId).Distinct().Count();

        return new ActualSqlAttendanceContextDto
        {
            BusinessDate = businessDate,
            ActiveEmployees = activeEmployees.Count,
            PresentToday = presentCount,
            LateToday = lateCount,
            AbsentToday = absentCount,
            OnLeaveToday = leaveCount,
            NotYetMarkedToday = Math.Max(0, activeEmployees.Count - markedCount)
        };
    }
}
