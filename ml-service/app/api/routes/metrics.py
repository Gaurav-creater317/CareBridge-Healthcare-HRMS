from fastapi import APIRouter, HTTPException, status

from app.schemas.metrics_schema import ModelMetricsResponse
from app.services.model_service import ModelNotReadyError, model_service

router = APIRouter(tags=["Metrics"])


@router.get("/model/metrics", response_model=ModelMetricsResponse)
def get_model_metrics() -> ModelMetricsResponse:
    try:
        metrics = model_service.get_metrics()
        return ModelMetricsResponse(**metrics)
    except ModelNotReadyError as exc:
        raise HTTPException(
            status_code=status.HTTP_503_SERVICE_UNAVAILABLE,
            detail=str(exc),
        ) from exc
