from datetime import datetime, timezone
from fastapi import APIRouter

from app.core.config import settings
from app.services.model_service import model_service

router = APIRouter(tags=["Health"])


@router.get("/health")
def health_check() -> dict[str, object]:
    return {
        "service": settings.app_name,
        "version": settings.app_version,
        "status": "Healthy",
        "modelLoaded": model_service.is_model_ready(),
        "timestampUtc": datetime.now(timezone.utc).isoformat(),
    }
