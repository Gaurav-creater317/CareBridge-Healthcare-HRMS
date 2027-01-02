import json
from typing import Any
import joblib
import pandas as pd
from sklearn.metrics import (
    accuracy_score,
    confusion_matrix,
    f1_score,
    precision_score,
    recall_score,
)
from sklearn.model_selection import train_test_split

from app.core.config import settings
from app.utils.preprocessing import TARGET_COLUMN, prepare_features_frame, validate_dataset


def evaluate_and_save_metrics(
    pipeline: Any,
    x_test: pd.DataFrame,
    y_test: pd.Series,
    test_metadata: pd.DataFrame,
    dataset_rows: int,
    train_count: int,
) -> dict[str, Any]:
    y_pred = pipeline.predict(x_test)
    y_prob = pipeline.predict_proba(x_test)[:, 1]

    cm = confusion_matrix(y_test, y_pred, labels=[0, 1])
    tn, fp, fn, tp = (int(cm[0, 0]), int(cm[0, 1]), int(cm[1, 0]), int(cm[1, 1]))

    classifier = pipeline.named_steps["classifier"]
    preprocessor = pipeline.named_steps["preprocessor"]
    feature_names = list(preprocessor.get_feature_names_out())
    importances = classifier.feature_importances_

    importance_items = sorted(
        [
            {"feature": name.split("__", 1)[-1], "importance": round(float(score), 4)}
            for name, score in zip(feature_names, importances)
        ],
        key=lambda item: item["importance"],
        reverse=True,
    )[:8]

    samples: list[dict[str, Any]] = []
    for row_idx in range(min(12, len(test_metadata))):
        samples.append(
            {
                "employee_id": str(test_metadata.iloc[row_idx]["employee_id"]),
                "department": str(test_metadata.iloc[row_idx]["department"]),
                "actual_label": int(y_test.iloc[row_idx]),
                "predicted_label": int(y_pred[row_idx]),
                "high_risk_probability": round(float(y_prob[row_idx]), 4),
            }
        )

    metrics_payload: dict[str, Any] = {
        "model_name": "Employee Absenteeism Risk Classifier",
        "algorithm": "RandomForestClassifier (scikit-learn)",
        "dataset_rows": dataset_rows,
        "train_sample_count": train_count,
        "test_sample_count": len(y_test),
        "accuracy": round(float(accuracy_score(y_test, y_pred)), 4),
        "precision": round(float(precision_score(y_test, y_pred, zero_division=0)), 4),
        "recall": round(float(recall_score(y_test, y_pred, zero_division=0)), 4),
        "f1_score": round(float(f1_score(y_test, y_pred, zero_division=0)), 4),
        "confusion_matrix": {
            "true_negative": tn,
            "false_positive": fp,
            "false_negative": fn,
            "true_positive": tp,
        },
        "feature_importances": importance_items,
        "actual_vs_predicted_samples": samples,
        "synthetic_data_limitations": [
            "Model is trained on synthetic attendance records rather than multi-year historical payroll/HR logs.",
            "Accuracy on synthetic distributions does not guarantee identical generalization on live hospital shifts.",
            "Real production deployment requires continuous calibration with verified SQL Server AttendanceRecords and LeaveRequests.",
        ],
    }

    settings.metrics_path.parent.mkdir(parents=True, exist_ok=True)
    with settings.metrics_path.open("w", encoding="utf-8") as handle:
        json.dump(metrics_payload, handle, indent=2)

    return metrics_payload


def evaluate_saved_model() -> dict[str, Any]:
    if not settings.model_path.exists():
        raise FileNotFoundError("Trained model artifact not found. Run 'python -m training.train_model' first.")

    df = pd.read_csv(settings.dataset_path)
    validate_dataset(df)
    features = prepare_features_frame(df)
    target = df[TARGET_COLUMN].astype(int)

    x_train, x_test, y_train, y_test, _, idx_test = train_test_split(
        features,
        target,
        df.index,
        test_size=settings.test_size,
        random_state=settings.random_state,
        stratify=target,
    )

    pipeline = joblib.load(settings.model_path)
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
    result = evaluate_saved_model()
    print(json.dumps(result, indent=2))
