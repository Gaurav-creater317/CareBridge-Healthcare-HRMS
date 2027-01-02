from fastapi import APIRouter, HTTPException, Query, status

from app.schemas.prediction_schema import (
    AbsenteeismPredictRequest,
    AbsenteeismPredictResponse,
    PredictionListResponse,
    PredictionSummaryResponse,
)
from app.services.model_service import ModelNotReadyError
from app.services.prediction_service import (
    get_batch_predictions,
    get_predictions_summary,
    predict_single_employee,
)

router = APIRouter(tags=["Predictions"])


@router.post("/predict", response_model=AbsenteeismPredictResponse)
def predict_employee_absenteeism(request: AbsenteeismPredictRequest) -> AbsenteeismPredictResponse:
    try:
        return predict_single_employee(request)
    except ModelNotReadyError as exc:
        raise HTTPException(status_code=status.HTTP_503_SERVICE_UNAVAILABLE, detail=str(exc)) from exc
    except ValueError as exc:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail=str(exc)) from exc


@router.get("/predictions", response_model=PredictionListResponse)
def list_predictions(
    department: str | None = Query(default=None),
    limit: int = Query(default=100, ge=1, le=500),
) -> PredictionListResponse:
    try:
        return get_batch_predictions(department=department, limit=limit)
    except ModelNotReadyError as exc:
        raise HTTPException(status_code=status.HTTP_503_SERVICE_UNAVAILABLE, detail=str(exc)) from exc
    except ValueError as exc:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail=str(exc)) from exc


@router.get("/predictions/summary", response_model=PredictionSummaryResponse)
def predictions_summary() -> PredictionSummaryResponse:
    try:
        return get_predictions_summary()
    except ModelNotReadyError as exc:
        raise HTTPException(status_code=status.HTTP_503_SERVICE_UNAVAILABLE, detail=str(exc)) from exc
    except ValueError as exc:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail=str(exc)) from exc
