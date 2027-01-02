from typing import Literal
from pydantic import BaseModel, Field


DepartmentLiteral = Literal[
    "Medical",
    "Nursing",
    "Pharmacy",
    "Laboratory",
    "Radiology",
    "Admin",
    "Support",
]

DayOfWeekLiteral = Literal[
    "Monday",
    "Tuesday",
    "Wednesday",
    "Thursday",
    "Friday",
    "Saturday",
]

ShiftLiteral = Literal["Day", "Night"]


class AbsenteeismPredictRequest(BaseModel):
    employee_id: str | None = Field(default=None, max_length=30)
    department: DepartmentLiteral
    historical_attendance_rate: float = Field(ge=0.0, le=100.0)
    previous_absent_days: int = Field(ge=0, le=31)
    previous_late_arrivals: int = Field(ge=0, le=31)
    leave_history_count: int = Field(ge=0, le=30)
    day_of_week: DayOfWeekLiteral
    month: int = Field(ge=1, le=12)
    working_days: int = Field(ge=1, le=31)
    shift: ShiftLiteral = "Day"


class AbsenteeismPredictResponse(BaseModel):
    employee_id: str | None
    department: str
    predicted_absenteeism_risk: int
    risk_label: str
    high_risk_probability: float
    low_risk_probability: float
    contributing_factors: list[str]
    disclaimer: str


class EmployeePredictionItem(BaseModel):
    employee_id: str
    department: str
    shift: str
    historical_attendance_rate: float
    previous_absent_days: int
    previous_late_arrivals: int
    leave_history_count: int
    actual_label: int
    predicted_risk: int
    risk_label: str
    high_risk_probability: float


class DepartmentRiskSummary(BaseModel):
    department: str
    total_employees: int
    high_risk_count: int
    low_risk_count: int
    high_risk_percentage: float
    average_risk_probability: float
    staffing_risk_level: str


class PredictionListResponse(BaseModel):
    total_evaluated: int
    high_risk_count: int
    low_risk_count: int
    predictions: list[EmployeePredictionItem]


class PredictionSummaryResponse(BaseModel):
    dataset_source: str
    total_evaluated: int
    high_risk_count: int
    low_risk_count: int
    high_risk_rate_percent: float
    actual_high_risk_count: int
    predicted_vs_actual_match_count: int
    department_breakdown: list[DepartmentRiskSummary]
    potential_shortage_departments: list[str]
    disclaimer: str
