# CareBridge Employee Absenteeism ML Service

Standalone **Python 3.11 + FastAPI + scikit-learn** microservice predicting employee absenteeism risk (`Low Risk = 0`, `High Risk = 1`) using a **Random Forest Classifier**.

---

## Architecture & Workflow

```text
data/absenteeism_dataset.csv
        │
        ▼
app/utils/preprocessing.py  (excludes employee_id, imputes missing values, one-hot encodes categories)
        │
        ▼
training/train_model.py     (80/20 stratified split, RandomForestClassifier n_estimators=150, random_state=42)
        │
        ├──► models/absenteeism_model.joblib
        └──► models/model_metrics.json  (Accuracy, Precision, Recall, F1, Confusion Matrix)
        │
        ▼
FastAPI REST API (:5107) ──► CareBridge.HrmsService (:5106) ──► YARP Gateway (:5000) ──► React Dashboard
```

> **Important Security Note:** `ml-service` is internal-only (`http://localhost:5107`). The React frontend never calls it directly; all requests pass through YARP Gateway (`:5000`) and JWT/RBAC checks in `CareBridge.HrmsService` (`:5106`).

---

## Feature Selection & Data Leakage Prevention

- **Included Historical Features:** `department`, `historical_attendance_rate`, `previous_absent_days`, `previous_late_arrivals`, `leave_history_count`, `day_of_week`, `month`, `working_days`, `shift`.
- **Excluded Column:** `employee_id` is excluded from model inputs so the classifier learns attendance patterns rather than memorizing employee IDs.
- **No Future Leakage:** All features describe historical behavior prior to the prediction window.

---

## Setup, Training & Running Locally

```powershell
cd ml-service
& "C:\Users\Carl the Legend\AppData\Local\Programs\Python\Python311\python.exe" -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt

# 1. Generate synthetic dataset (if absent), train Random Forest, and compute test metrics
python -m training.train_model

# 2. Run automated unit & API tests
pytest -v

# 3. Start FastAPI service on port 5107 (Swagger at http://localhost:5107/docs)
uvicorn app.main:app --host 127.0.0.1 --port 5107
```

---

## Evaluation Notes & Synthetic Data Limitations

- **Actual Labels vs Predictions vs Probabilities vs Metrics:**
  - *Actual label:* Known target (`0` or `1`) in the held-out test set.
  - *Model prediction:* Predicted class (`0` = Low Risk, `1` = High Risk).
  - *Prediction probability:* `predict_proba` confidence (`0.0` to `1.0`) for High Risk.
  - *Evaluation metrics:* Accuracy, Precision, Recall, F1-score, and Confusion Matrix measured on the unseen 20% test split.
- **Limitations:** Synthetic records cannot capture real seasonal hospital surges, personal emergencies, or multi-year payroll cycles. Use predictions only as advisory staffing insights alongside real SQL Server attendance logs.
