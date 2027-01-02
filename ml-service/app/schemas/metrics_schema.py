from pydantic import BaseModel, ConfigDict


class ConfusionMatrixCounts(BaseModel):
    true_negative: int
    false_positive: int
    false_negative: int
    true_positive: int


class FeatureImportanceItem(BaseModel):
    feature: str
    importance: float


class ActualVsPredictedSample(BaseModel):
    employee_id: str
    department: str
    actual_label: int
    predicted_label: int
    high_risk_probability: float


class ModelMetricsResponse(BaseModel):
    model_config = ConfigDict(protected_namespaces=())

    model_name: str
    algorithm: str
    dataset_rows: int
    train_sample_count: int
    test_sample_count: int
    accuracy: float
    precision: float
    recall: float
    f1_score: float
    confusion_matrix: ConfusionMatrixCounts
    feature_importances: list[FeatureImportanceItem]
    actual_vs_predicted_samples: list[ActualVsPredictedSample]
    synthetic_data_limitations: list[str]
