from pathlib import Path
from pydantic import ConfigDict
from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    model_config = ConfigDict(protected_namespaces=())

    app_name: str = "CareBridge Employee Absenteeism ML Service"
    app_version: str = "1.0.0"
    host: str = "127.0.0.1"
    port: int = 5107
    random_state: int = 42
    test_size: float = 0.2

    base_dir: Path = Path(__file__).resolve().parents[2]
    dataset_path: Path = base_dir / "data" / "absenteeism_dataset.csv"
    model_path: Path = base_dir / "models" / "absenteeism_model.joblib"
    metrics_path: Path = base_dir / "models" / "model_metrics.json"


settings = Settings()
