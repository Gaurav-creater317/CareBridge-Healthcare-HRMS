from fastapi import FastAPI

from app.api.routes import health, metrics, predictions
from app.core.config import settings

app = FastAPI(
    title=settings.app_name,
    version=settings.app_version,
    description=(
        "Standalone Python FastAPI microservice predicting employee absenteeism risk "
        "using a Random Forest Classifier trained on synthetic attendance records."
    ),
)

app.include_router(health.router)
app.include_router(metrics.router)
app.include_router(predictions.router)
