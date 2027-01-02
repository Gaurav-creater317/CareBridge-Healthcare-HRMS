import numpy as np
import pandas as pd
from sklearn.compose import ColumnTransformer
from sklearn.impute import SimpleImputer
from sklearn.pipeline import Pipeline
from sklearn.preprocessing import OneHotEncoder

ID_COLUMN = "employee_id"
TARGET_COLUMN = "absenteeism_risk"

NUMERIC_FEATURES = [
    "historical_attendance_rate",
    "previous_absent_days",
    "previous_late_arrivals",
    "leave_history_count",
    "month",
    "working_days",
]

CATEGORICAL_FEATURES = [
    "department",
    "day_of_week",
    "shift",
]

FEATURE_COLUMNS = NUMERIC_FEATURES + CATEGORICAL_FEATURES
REQUIRED_DATASET_COLUMNS = [ID_COLUMN] + FEATURE_COLUMNS + [TARGET_COLUMN]


def validate_dataset(df: pd.DataFrame) -> None:
    if df.empty:
        raise ValueError("Absenteeism dataset CSV is empty.")

    missing_columns = [col for col in REQUIRED_DATASET_COLUMNS if col not in df.columns]
    if missing_columns:
        raise ValueError(f"Dataset is missing required columns: {', '.join(missing_columns)}")

    if df[TARGET_COLUMN].isna().any():
        raise ValueError("Target column 'absenteeism_risk' contains missing values.")

    valid_targets = set(df[TARGET_COLUMN].astype(int).unique())
    if not valid_targets.issubset({0, 1}):
        raise ValueError("Target column 'absenteeism_risk' must only contain 0 or 1.")


def prepare_features_frame(df: pd.DataFrame) -> pd.DataFrame:
    # Explicitly select only approved historical features; employee_id is excluded to prevent memorization.
    missing = [col for col in FEATURE_COLUMNS if col not in df.columns]
    if missing:
        raise ValueError(f"Input data is missing required features: {', '.join(missing)}")

    features = df[FEATURE_COLUMNS].copy()
    for col in NUMERIC_FEATURES:
        features[col] = pd.to_numeric(features[col], errors="coerce")

    for col in CATEGORICAL_FEATURES:
        features[col] = (
            features[col]
            .map(lambda val: val.strip() if isinstance(val, str) else val)
            .where(lambda s: s.notna(), np.nan)
            .astype(object)
        )

    return features


def build_preprocessor() -> ColumnTransformer:
    numeric_pipeline = Pipeline(
        steps=[
            ("imputer", SimpleImputer(strategy="median")),
        ]
    )

    categorical_pipeline = Pipeline(
        steps=[
            ("imputer", SimpleImputer(strategy="most_frequent")),
            ("encoder", OneHotEncoder(handle_unknown="ignore", sparse_output=False)),
        ]
    )

    return ColumnTransformer(
        transformers=[
            ("numeric", numeric_pipeline, NUMERIC_FEATURES),
            ("categorical", categorical_pipeline, CATEGORICAL_FEATURES),
        ]
    )
