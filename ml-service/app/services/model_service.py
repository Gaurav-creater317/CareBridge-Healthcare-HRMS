import json
from typing import Any
import joblib

from app.core.config import settings


class ModelNotReadyError(RuntimeError):
    pass


class ModelService:
    def __init__(self) -> None:
        self._pipeline: Any | None = None
        self._metrics: dict[str, Any] | None = None

    def is_model_ready(self) -> bool:
        return settings.model_path.exists() and settings.metrics_path.exists()

    def get_pipeline(self) -> Any:
        if self._pipeline is None:
            if not settings.model_path.exists():
                raise ModelNotReadyError(
                    "Trained model file not found. Run 'python -m training.train_model' first."
                )
            self._pipeline = joblib.load(settings.model_path)
        return self._pipeline

    def get_metrics(self) -> dict[str, Any]:
        if self._metrics is None:
            if not settings.metrics_path.exists():
                raise ModelNotReadyError(
                    "Model metrics file not found. Run 'python -m training.evaluate_model' first."
                )
            with settings.metrics_path.open("r", encoding="utf-8") as handle:
                self._metrics = json.load(handle)
        return self._metrics

    def reload(self) -> None:
        self._pipeline = None
        self._metrics = None


model_service = ModelService()
