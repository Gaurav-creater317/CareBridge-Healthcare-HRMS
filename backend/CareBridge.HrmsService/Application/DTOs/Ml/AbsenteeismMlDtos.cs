using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CareBridge.HrmsService.Application.DTOs.Ml;

public class MlConfusionMatrixDto
{
    [JsonPropertyName("true_negative")]
    public int TrueNegative { get; set; }

    [JsonPropertyName("false_positive")]
    public int FalsePositive { get; set; }

    [JsonPropertyName("false_negative")]
    public int FalseNegative { get; set; }

    [JsonPropertyName("true_positive")]
    public int TruePositive { get; set; }
}

public class MlFeatureImportanceDto
{
    [JsonPropertyName("feature")]
    public string Feature { get; set; } = string.Empty;

    [JsonPropertyName("importance")]
    public double Importance { get; set; }
}

public class MlActualVsPredictedSampleDto
{
    [JsonPropertyName("employee_id")]
    public string EmployeeId { get; set; } = string.Empty;

    [JsonPropertyName("department")]
    public string Department { get; set; } = string.Empty;

    [JsonPropertyName("actual_label")]
    public int ActualLabel { get; set; }

    [JsonPropertyName("predicted_label")]
    public int PredictedLabel { get; set; }

    [JsonPropertyName("high_risk_probability")]
    public double HighRiskProbability { get; set; }
}

public class MlModelMetricsDto
{
    [JsonPropertyName("model_name")]
    public string ModelName { get; set; } = string.Empty;

    [JsonPropertyName("algorithm")]
    public string Algorithm { get; set; } = string.Empty;

    [JsonPropertyName("dataset_rows")]
    public int DatasetRows { get; set; }

    [JsonPropertyName("train_sample_count")]
    public int TrainSampleCount { get; set; }

    [JsonPropertyName("test_sample_count")]
    public int TestSampleCount { get; set; }

    [JsonPropertyName("accuracy")]
    public double Accuracy { get; set; }

    [JsonPropertyName("precision")]
    public double Precision { get; set; }

    [JsonPropertyName("recall")]
    public double Recall { get; set; }

    [JsonPropertyName("f1_score")]
    public double F1Score { get; set; }

    [JsonPropertyName("confusion_matrix")]
    public MlConfusionMatrixDto ConfusionMatrix { get; set; } = new();

    [JsonPropertyName("feature_importances")]
    public List<MlFeatureImportanceDto> FeatureImportances { get; set; } = [];

    [JsonPropertyName("actual_vs_predicted_samples")]
    public List<MlActualVsPredictedSampleDto> ActualVsPredictedSamples { get; set; } = [];

    [JsonPropertyName("synthetic_data_limitations")]
    public List<string> SyntheticDataLimitations { get; set; } = [];
}

public class MlEmployeePredictionDto
{
    [JsonPropertyName("employee_id")]
    public string EmployeeId { get; set; } = string.Empty;

    [JsonPropertyName("department")]
    public string Department { get; set; } = string.Empty;

    [JsonPropertyName("shift")]
    public string Shift { get; set; } = string.Empty;

    [JsonPropertyName("historical_attendance_rate")]
    public double HistoricalAttendanceRate { get; set; }

    [JsonPropertyName("previous_absent_days")]
    public int PreviousAbsentDays { get; set; }

    [JsonPropertyName("previous_late_arrivals")]
    public int PreviousLateArrivals { get; set; }

    [JsonPropertyName("leave_history_count")]
    public int LeaveHistoryCount { get; set; }

    [JsonPropertyName("actual_label")]
    public int ActualLabel { get; set; }

    [JsonPropertyName("predicted_risk")]
    public int PredictedRisk { get; set; }

    [JsonPropertyName("risk_label")]
    public string RiskLabel { get; set; } = string.Empty;

    [JsonPropertyName("high_risk_probability")]
    public double HighRiskProbability { get; set; }
}

public class MlPredictionListDto
{
    [JsonPropertyName("total_evaluated")]
    public int TotalEvaluated { get; set; }

    [JsonPropertyName("high_risk_count")]
    public int HighRiskCount { get; set; }

    [JsonPropertyName("low_risk_count")]
    public int LowRiskCount { get; set; }

    [JsonPropertyName("predictions")]
    public List<MlEmployeePredictionDto> Predictions { get; set; } = [];
}

public class MlDepartmentRiskDto
{
    [JsonPropertyName("department")]
    public string Department { get; set; } = string.Empty;

    [JsonPropertyName("total_employees")]
    public int TotalEmployees { get; set; }

    [JsonPropertyName("high_risk_count")]
    public int HighRiskCount { get; set; }

    [JsonPropertyName("low_risk_count")]
    public int LowRiskCount { get; set; }

    [JsonPropertyName("high_risk_percentage")]
    public double HighRiskPercentage { get; set; }

    [JsonPropertyName("average_risk_probability")]
    public double AverageRiskProbability { get; set; }

    [JsonPropertyName("staffing_risk_level")]
    public string StaffingRiskLevel { get; set; } = string.Empty;
}

public class MlPredictionSummaryDto
{
    [JsonPropertyName("dataset_source")]
    public string DatasetSource { get; set; } = string.Empty;

    [JsonPropertyName("total_evaluated")]
    public int TotalEvaluated { get; set; }

    [JsonPropertyName("high_risk_count")]
    public int HighRiskCount { get; set; }

    [JsonPropertyName("low_risk_count")]
    public int LowRiskCount { get; set; }

    [JsonPropertyName("high_risk_rate_percent")]
    public double HighRiskRatePercent { get; set; }

    [JsonPropertyName("actual_high_risk_count")]
    public int ActualHighRiskCount { get; set; }

    [JsonPropertyName("predicted_vs_actual_match_count")]
    public int PredictedVsActualMatchCount { get; set; }

    [JsonPropertyName("department_breakdown")]
    public List<MlDepartmentRiskDto> DepartmentBreakdown { get; set; } = [];

    [JsonPropertyName("potential_shortage_departments")]
    public List<string> PotentialShortageDepartments { get; set; } = [];

    [JsonPropertyName("disclaimer")]
    public string Disclaimer { get; set; } = string.Empty;
}

public class ActualSqlAttendanceContextDto
{
    public DateOnly BusinessDate { get; set; }
    public int ActiveEmployees { get; set; }
    public int PresentToday { get; set; }
    public int LateToday { get; set; }
    public int AbsentToday { get; set; }
    public int OnLeaveToday { get; set; }
    public int NotYetMarkedToday { get; set; }
}

public class MlOverviewResponseDto
{
    public bool ServiceAvailable { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
    public string DataSourceNote { get; set; } = string.Empty;
    public MlModelMetricsDto? Metrics { get; set; }
    public MlPredictionSummaryDto? Summary { get; set; }
    public List<MlEmployeePredictionDto> Predictions { get; set; } = [];
    public ActualSqlAttendanceContextDto ActualAttendanceContext { get; set; } = new();
}

public class MlPredictRequestDto
{
    [StringLength(30)]
    [JsonPropertyName("employee_id")]
    public string? EmployeeId { get; set; }

    [Required]
    [JsonPropertyName("department")]
    public string Department { get; set; } = "Nursing";

    [Range(0, 100)]
    [JsonPropertyName("historical_attendance_rate")]
    public double HistoricalAttendanceRate { get; set; }

    [Range(0, 31)]
    [JsonPropertyName("previous_absent_days")]
    public int PreviousAbsentDays { get; set; }

    [Range(0, 31)]
    [JsonPropertyName("previous_late_arrivals")]
    public int PreviousLateArrivals { get; set; }

    [Range(0, 30)]
    [JsonPropertyName("leave_history_count")]
    public int LeaveHistoryCount { get; set; }

    [Required]
    [JsonPropertyName("day_of_week")]
    public string DayOfWeek { get; set; } = "Monday";

    [Range(1, 12)]
    [JsonPropertyName("month")]
    public int Month { get; set; } = 1;

    [Range(1, 31)]
    [JsonPropertyName("working_days")]
    public int WorkingDays { get; set; } = 24;

    [Required]
    [JsonPropertyName("shift")]
    public string Shift { get; set; } = "Day";
}

public class MlPredictResponseDto
{
    [JsonPropertyName("employee_id")]
    public string? EmployeeId { get; set; }

    [JsonPropertyName("department")]
    public string Department { get; set; } = string.Empty;

    [JsonPropertyName("predicted_absenteeism_risk")]
    public int PredictedAbsenteeismRisk { get; set; }

    [JsonPropertyName("risk_label")]
    public string RiskLabel { get; set; } = string.Empty;

    [JsonPropertyName("high_risk_probability")]
    public double HighRiskProbability { get; set; }

    [JsonPropertyName("low_risk_probability")]
    public double LowRiskProbability { get; set; }

    [JsonPropertyName("contributing_factors")]
    public List<string> ContributingFactors { get; set; } = [];

    [JsonPropertyName("disclaimer")]
    public string Disclaimer { get; set; } = string.Empty;
}

public class DepartmentStaffingRiskDto
{
    public string Department { get; set; } = string.Empty;
    public int TotalEmployees { get; set; }
    public int HighRiskCount { get; set; }
    public double HighRiskPercentage { get; set; }
    public string StaffingRiskLevel { get; set; } = string.Empty;
}

public class HealthcareStaffingInsightDto
{
    public bool ServiceAvailable { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
    public string DataOriginNote { get; set; } = string.Empty;
    public string OverallRiskLevel { get; set; } = string.Empty;
    public int TotalEvaluatedStaff { get; set; }
    public int PredictedHighRiskCount { get; set; }
    public double PredictedHighRiskRatePercent { get; set; }
    public List<string> PotentialShortageDepartments { get; set; } = [];
    public List<DepartmentStaffingRiskDto> Departments { get; set; } = [];
    public DateOnly BusinessDate { get; set; }
    public int ActualActiveEmployees { get; set; }
    public int ActualPresentToday { get; set; }
    public int ActualAbsentOrLeaveToday { get; set; }
}
