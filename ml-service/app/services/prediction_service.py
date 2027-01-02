import pandas as pd

from app.core.config import settings
from app.schemas.prediction_schema import (
    AbsenteeismPredictRequest,
    AbsenteeismPredictResponse,
    DepartmentRiskSummary,
    EmployeePredictionItem,
    PredictionListResponse,
    PredictionSummaryResponse,
)
from app.services.model_service import ModelNotReadyError, model_service
from app.utils.preprocessing import ID_COLUMN, TARGET_COLUMN, prepare_features_frame, validate_dataset


PREDICTION_DISCLAIMER = (
    "ML risk predictions are trained on synthetic attendance data for staffing insight only "
    "and are separate from actual SQL Server attendance records."
)


def _derive_contributing_factors(request: AbsenteeismPredictRequest) -> list[str]:
    factors: list[str] = []
    if request.historical_attendance_rate < 82.0:
        factors.append(f"Low historical attendance rate ({request.historical_attendance_rate:.1f}%)")
    if request.previous_absent_days >= 4:
        factors.append(f"Elevated prior absent days ({request.previous_absent_days})")
    if request.previous_late_arrivals >= 4:
        factors.append(f"Frequent prior late arrivals ({request.previous_late_arrivals})")
    if request.leave_history_count >= 3:
        factors.append(f"Higher prior leave count ({request.leave_history_count})")
    if request.shift == "Night":
        factors.append("Night shift schedule exposure")
    if not factors:
        factors.append("Stable historical attendance and punctuality indicators")
    return factors


def _classify_department_staffing_risk(high_risk_percentage: float) -> str:
    if high_risk_percentage >= 40.0:
        return "High"
    if high_risk_percentage >= 25.0:
        return "Moderate"
    return "Low"


def _load_evaluated_dataset_predictions() -> pd.DataFrame:
    if not settings.dataset_path.exists():
        raise ModelNotReadyError("Absenteeism dataset CSV file was not found.")

    raw_df = pd.read_csv(settings.dataset_path)
    validate_dataset(raw_df)

    pipeline = model_service.get_pipeline()
    feature_df = prepare_features_frame(raw_df)

    predicted_classes = pipeline.predict(feature_df)
    predicted_probs = pipeline.predict_proba(feature_df)[:, 1]

    result_df = pd.DataFrame(
        {
            "employee_id": raw_df[ID_COLUMN].astype(str),
            "department": feature_df["department"].fillna("Unknown").astype(str),
            "shift": feature_df["shift"].fillna("Day").astype(str),
            "historical_attendance_rate": feature_df["historical_attendance_rate"].fillna(
                feature_df["historical_attendance_rate"].median()
            ),
            "previous_absent_days": feature_df["previous_absent_days"].fillna(0).astype(int),
            "previous_late_arrivals": feature_df["previous_late_arrivals"].fillna(0).astype(int),
            "leave_history_count": feature_df["leave_history_count"].fillna(0).astype(int),
            "actual_label": raw_df[TARGET_COLUMN].astype(int),
            "predicted_risk": predicted_classes.astype(int),
            "high_risk_probability": predicted_probs.astype(float),
        }
    )

    # Aggregate one representative latest profile per synthetic employee so counts reflect unique staff.
    return result_df.drop_duplicates(subset=["employee_id"], keep="last").reset_index(drop=True)


def predict_single_employee(request: AbsenteeismPredictRequest) -> AbsenteeismPredictResponse:
    pipeline = model_service.get_pipeline()
    input_df = pd.DataFrame([request.model_dump(exclude={"employee_id"})])
    feature_df = prepare_features_frame(input_df)

    predicted_class = int(pipeline.predict(feature_df)[0])
    probabilities = pipeline.predict_proba(feature_df)[0]
    low_prob = round(float(probabilities[0]), 4)
    high_prob = round(float(probabilities[1]), 4)

    return AbsenteeismPredictResponse(
        employee_id=request.employee_id,
        department=request.department,
        predicted_absenteeism_risk=predicted_class,
        risk_label="High Risk" if predicted_class == 1 else "Low Risk",
        high_risk_probability=high_prob,
        low_risk_probability=low_prob,
        contributing_factors=_derive_contributing_factors(request),
        disclaimer=PREDICTION_DISCLAIMER,
    )


def get_batch_predictions(department: str | None = None, limit: int = 100) -> PredictionListResponse:
    evaluated_df = _load_evaluated_dataset_predictions()
    if department:
        evaluated_df = evaluated_df[
            evaluated_df["department"].str.lower() == department.strip().lower()
        ]

    high_risk_count = int((evaluated_df["predicted_risk"] == 1).sum())
    low_risk_count = int((evaluated_df["predicted_risk"] == 0).sum())

    ordered_df = evaluated_df.sort_values(by="high_risk_probability", ascending=False).head(limit)
    items = [
        EmployeePredictionItem(
            employee_id=str(row["employee_id"]),
            department=str(row["department"]),
            shift=str(row["shift"]),
            historical_attendance_rate=round(float(row["historical_attendance_rate"]), 2),
            previous_absent_days=int(row["previous_absent_days"]),
            previous_late_arrivals=int(row["previous_late_arrivals"]),
            leave_history_count=int(row["leave_history_count"]),
            actual_label=int(row["actual_label"]),
            predicted_risk=int(row["predicted_risk"]),
            risk_label="High Risk" if int(row["predicted_risk"]) == 1 else "Low Risk",
            high_risk_probability=round(float(row["high_risk_probability"]), 4),
        )
        for _, row in ordered_df.iterrows()
    ]

    return PredictionListResponse(
        total_evaluated=len(evaluated_df),
        high_risk_count=high_risk_count,
        low_risk_count=low_risk_count,
        predictions=items,
    )


def get_predictions_summary() -> PredictionSummaryResponse:
    evaluated_df = _load_evaluated_dataset_predictions()
    total_evaluated = len(evaluated_df)
    high_risk_count = int((evaluated_df["predicted_risk"] == 1).sum())
    low_risk_count = int((evaluated_df["predicted_risk"] == 0).sum())
    actual_high_risk_count = int((evaluated_df["actual_label"] == 1).sum())
    match_count = int((evaluated_df["predicted_risk"] == evaluated_df["actual_label"]).sum())
    high_risk_rate = round((high_risk_count / total_evaluated) * 100.0, 2) if total_evaluated else 0.0

    department_breakdown: list[DepartmentRiskSummary] = []
    shortage_departments: list[str] = []

    for dept_name, group in evaluated_df.groupby("department"):
        dept_total = len(group)
        dept_high = int((group["predicted_risk"] == 1).sum())
        dept_low = dept_total - dept_high
        dept_high_pct = round((dept_high / dept_total) * 100.0, 2) if dept_total else 0.0
        avg_prob = round(float(group["high_risk_probability"].mean()), 4) if dept_total else 0.0
        risk_level = _classify_department_staffing_risk(dept_high_pct)

        if risk_level in ("High", "Moderate"):
            shortage_departments.append(str(dept_name))

        department_breakdown.append(
            DepartmentRiskSummary(
                department=str(dept_name),
                total_employees=dept_total,
                high_risk_count=dept_high,
                low_risk_count=dept_low,
                high_risk_percentage=dept_high_pct,
                average_risk_probability=avg_prob,
                staffing_risk_level=risk_level,
            )
        )

    department_breakdown.sort(key=lambda item: item.high_risk_percentage, reverse=True)

    return PredictionSummaryResponse(
        dataset_source=settings.dataset_path.name,
        total_evaluated=total_evaluated,
        high_risk_count=high_risk_count,
        low_risk_count=low_risk_count,
        high_risk_rate_percent=high_risk_rate,
        actual_high_risk_count=actual_high_risk_count,
        predicted_vs_actual_match_count=match_count,
        department_breakdown=department_breakdown,
        potential_shortage_departments=shortage_departments,
        disclaimer=PREDICTION_DISCLAIMER,
    )
