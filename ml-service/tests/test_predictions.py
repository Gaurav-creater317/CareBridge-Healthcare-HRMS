import pandas as pd
import pytest
from fastapi.testclient import TestClient

from app.core.config import settings
from app.main import app
from app.services.model_service import model_service
from app.utils.preprocessing import ID_COLUMN, prepare_features_frame, validate_dataset
from training.train_model import train_and_save_model

client = TestClient(app)


@pytest.fixture(scope="module", autouse=True)
def ensure_trained_model() -> None:
    train_and_save_model()
    model_service.reload()


def test_dataset_loads_and_excludes_employee_id_feature() -> None:
    df = pd.read_csv(settings.dataset_path)
    validate_dataset(df)
    prepared = prepare_features_frame(df)
    assert ID_COLUMN not in prepared.columns
    assert "absenteeism_risk" not in prepared.columns


def test_model_metrics_endpoint() -> None:
    response = client.get("/model/metrics")
    assert response.status_code == 200
    data = response.json()
    assert 0.5 <= data["accuracy"] <= 1.0
    assert data["test_sample_count"] > 0
    assert len(data["actual_vs_predicted_samples"]) > 0


def test_predict_high_and_low_risk_cases() -> None:
    high_risk_payload = {
        "employee_id": "EMP-TEST-1",
        "department": "Nursing",
        "historical_attendance_rate": 68.5,
        "previous_absent_days": 8,
        "previous_late_arrivals": 7,
        "leave_history_count": 5,
        "day_of_week": "Monday",
        "month": 1,
        "working_days": 24,
        "shift": "Night",
    }
    res_high = client.post("/predict", json=high_risk_payload)
    assert res_high.status_code == 200
    body_high = res_high.json()
    assert body_high["predicted_absenteeism_risk"] == 1
    assert body_high["risk_label"] == "High Risk"
    assert body_high["high_risk_probability"] > 0.5

    low_risk_payload = {
        "employee_id": "EMP-TEST-2",
        "department": "Admin",
        "historical_attendance_rate": 97.5,
        "previous_absent_days": 0,
        "previous_late_arrivals": 0,
        "leave_history_count": 1,
        "day_of_week": "Wednesday",
        "month": 3,
        "working_days": 22,
        "shift": "Day",
    }
    res_low = client.post("/predict", json=low_risk_payload)
    assert res_low.status_code == 200
    body_low = res_low.json()
    assert body_low["predicted_absenteeism_risk"] == 0
    assert body_low["risk_label"] == "Low Risk"


def test_predictions_list_and_summary_endpoints() -> None:
    list_res = client.get("/predictions?limit=25")
    assert list_res.status_code == 200
    assert len(list_res.json()["predictions"]) == 25

    summary_res = client.get("/predictions/summary")
    assert summary_res.status_code == 200
    summary = summary_res.json()
    assert summary["total_evaluated"] >= 100
    assert len(summary["department_breakdown"]) == 7


def test_invalid_predict_request_returns_422() -> None:
    invalid_payload = {
        "department": "InvalidDept",
        "historical_attendance_rate": 140.0,
        "previous_absent_days": -2,
        "previous_late_arrivals": 1,
        "leave_history_count": 1,
        "day_of_week": "Monday",
        "month": 15,
        "working_days": 22,
        "shift": "Day",
    }
    response = client.post("/predict", json=invalid_payload)
    assert response.status_code == 422
