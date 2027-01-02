from pathlib import Path
import joblib
import numpy as np
import pandas as pd
from sklearn.ensemble import RandomForestClassifier
from sklearn.model_selection import train_test_split
from sklearn.pipeline import Pipeline

from app.core.config import settings
from app.utils.preprocessing import (
    TARGET_COLUMN,
    build_preprocessor,
    prepare_features_frame,
    validate_dataset,
)
from training.evaluate_model import evaluate_and_save_metrics


def create_synthetic_dataset(csv_path: Path, row_count: int = 420, random_state: int = 42) -> Path:
    rng = np.random.default_rng(random_state)

    departments = ["Medical", "Nursing", "Pharmacy", "Laboratory", "Radiology", "Admin", "Support"]
    dept_weights = [0.16, 0.24, 0.10, 0.10, 0.08, 0.14, 0.18]
    days = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"]

    records: list[dict[str, object]] = []
    for idx in range(row_count):
        emp_id = f"SYN-{1001 + idx}"
        dept = str(rng.choice(departments, p=dept_weights))
        day = str(rng.choice(days))
        month = int(rng.integers(1, 13))
        working_days = int(rng.integers(21, 27))
        shift = "Night" if (dept in ("Nursing", "Medical", "Support") and rng.random() < 0.35) else "Day"

        # Generate correlated historical attendance behavior with realistic department/shift variation.
        base_rate = 90.0
        if dept in ("Support", "Nursing"):
            base_rate -= 4.5
        if shift == "Night":
            base_rate -= 3.5

        historical_rate = float(np.clip(rng.normal(base_rate, 8.5), 60.0, 99.5))
        prev_absent = int(np.clip(rng.poisson(max(0.4, (96.0 - historical_rate) / 4.2)), 0, 14))
        prev_late = int(np.clip(rng.poisson(max(0.5, (95.0 - historical_rate) / 3.8)), 0, 15))
        leave_count = int(np.clip(rng.poisson(1.8 if historical_rate > 85 else 3.4), 0, 10))

        risk_score = (
            (85.0 - historical_rate) * 0.18
            + prev_absent * 0.42
            + prev_late * 0.24
            + leave_count * 0.20
            + (0.55 if shift == "Night" else 0.0)
            + (0.45 if day in ("Monday", "Saturday") else 0.0)
            + rng.normal(0.0, 0.85)
        )
        absenteeism_risk = int(risk_score >= 2.2)

        # Inject sparse realistic missing cells to verify preprocessing imputation.
        rate_cell: float | None = round(historical_rate, 2)
        shift_cell: str | None = shift
        if idx % 37 == 0:
            rate_cell = None
        if idx % 53 == 0:
            shift_cell = None

        records.append(
            {
                "employee_id": emp_id,
                "department": dept,
                "historical_attendance_rate": rate_cell,
                "previous_absent_days": prev_absent,
                "previous_late_arrivals": prev_late,
                "leave_history_count": leave_count,
                "day_of_week": day,
                "month": month,
                "working_days": working_days,
                "shift": shift_cell,
                "absenteeism_risk": absenteeism_risk,
            }
        )

    csv_path.parent.mkdir(parents=True, exist_ok=True)
    pd.DataFrame(records).to_csv(csv_path, index=False)
    return csv_path


def train_and_save_model() -> dict[str, object]:
    if not settings.dataset_path.exists():
        create_synthetic_dataset(settings.dataset_path, random_state=settings.random_state)

    df = pd.read_csv(settings.dataset_path)
    validate_dataset(df)

    features = prepare_features_frame(df)
    target = df[TARGET_COLUMN].astype(int)

    x_train, x_test, y_train, y_test, idx_train, idx_test = train_test_split(
        features,
        target,
        df.index,
        test_size=settings.test_size,
        random_state=settings.random_state,
        stratify=target,
    )

    pipeline = Pipeline(
        steps=[
            ("preprocessor", build_preprocessor()),
            (
                "classifier",
                RandomForestClassifier(
                    n_estimators=150,
                    max_depth=8,
                    min_samples_split=4,
                    random_state=settings.random_state,
                ),
            ),
        ]
    )

    pipeline.fit(x_train, y_train)

    settings.model_path.parent.mkdir(parents=True, exist_ok=True)
    joblib.dump(pipeline, settings.model_path)

    test_metadata = df.loc[idx_test, ["employee_id", "department"]].reset_index(drop=True)
    return evaluate_and_save_metrics(
        pipeline=pipeline,
        x_test=x_test,
        y_test=y_test,
        test_metadata=test_metadata,
        dataset_rows=len(df),
        train_count=len(x_train),
    )


if __name__ == "__main__":
    metrics = train_and_save_model()
    print(f"Model saved to: {settings.model_path}")
    print(
        f"Test Accuracy={metrics['accuracy']} | Precision={metrics['precision']} | "
        f"Recall={metrics['recall']} | F1={metrics['f1_score']}"
    )
