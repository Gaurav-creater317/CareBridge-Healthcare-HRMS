# Setup & Testing Guide

> For the living top-level overview and full 7-minute trainer demo flow, see the root [README](../README.md).

## 1. Prerequisites

- **.NET 8 SDK** (8.0+)
- **Python 3.11** (for `ml-service/.venv`)
- **Node.js** (18+ or 20+) & **npm**
- **Microsoft SQL Server** (`localhost`, `.\SQLEXPRESS`, or `(localdb)\MSSQLLocalDB`)

---

## 2. Environment & Local Secrets

1. **SQL Server Connection (`appsettings.json`):** Each microservice uses `HealthcareManagementDb`:
   ```text
   Server=localhost;Database=HealthcareManagementDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
   ```
2. **.NET User Secrets:** Configure identical `JwtSettings:SecretKey` (32+ characters) across `CareBridge.ApiGateway` and all 6 `.NET` microservices, plus `InternalServiceAuth:ApiKey` across all 6 domain microservices (instructions in root [README](../README.md)). Optionally set `AiServiceSettings:ApiKey` on `CareBridge.PatientService` and `CareBridge.HrmsService` for Groq AI features.
3. **Frontend (`frontend/.env`):** Points to the YARP API Gateway:
   ```env
   VITE_API_BASE_URL=http://localhost:5000/api
   ```

---

## 3. Restore, Build & Database Initialization

```powershell
dotnet restore backend\HealthcareManagement.sln
dotnet build backend\HealthcareManagement.sln
```
EF Core schemas/migrations (`dbo`, `auth`, `appt`, `clinical`, `billing`), Dapper HRMS seeding, and the 6 development accounts apply idempotently on microservice startup.

---

## 4. Running the Application (All Hosts)

1. **Backend (`.NET 8` Gateway + 6 Microservices):**  
   Open `backend\HealthcareManagement.sln` in Visual Studio -> **Configure Startup Projects -> Multiple startup projects** -> Set **Start** (`http` profile) for:
   - `CareBridge.ApiGateway` (`:5000`)
   - `CareBridge.IdentityService` (`:5101`)
   - `CareBridge.PatientService` (`:5102`)
   - `CareBridge.AppointmentService` (`:5103`)
   - `CareBridge.ClinicalService` (`:5104`)
   - `CareBridge.BillingService` (`:5105`)
   - `CareBridge.HrmsService` (`:5106`)
   Press **F5** or **Ctrl+F5** — Swagger UI opens automatically for every host (`/swagger`).

2. **Python FastAPI ML Service (`:5107`):**
   ```powershell
   cd ml-service
   .\.venv\Scripts\python.exe -m uvicorn app.main:app --host 127.0.0.1 --port 5107
   ```
   FastAPI Swagger UI: `http://127.0.0.1:5107/docs`

3. **React Frontend (`:5173`):**
   ```powershell
   cd frontend
   npm install
   npm run dev
   ```
   Open `http://localhost:5173`.

---

## 5. Development Login Credentials

| Role | Username | Email | Password |
|---|---|---|---|
| **Admin** | `admin` | `admin@healthcare.local` | `Admin@123` |
| **FrontDesk** | `frontdesk` | `frontdesk@healthcare.local` | `FrontDesk@123` |
| **Doctor** | `doctor` | `doctor@healthcare.local` | `Doctor@123` |
| **Nurse** | `nurse` | `nurse@healthcare.local` | `Nurse@123` |
| **BillingStaff** | `billing` | `billing@healthcare.local` | `Billing@123` |
| **Patient** | `patient` | `patient@healthcare.local` | `Patient@123` |

---

## 6. Verification Checklist

1. **Gateway & Swagger:** Verify `http://localhost:5000/swagger` aggregates all 6 `.NET` microservices and `http://127.0.0.1:5107/docs` loads Python ML endpoints.
2. **Front Desk (`frontdesk`):** Register patient (Manual & Groq AI), schedule appointment, submit pre-authorization (`PA-YYYY-XXXX`).
3. **Doctor (`doctor`) vs Nurse (`nurse`):** Both see `/care/dashboard` + aggregated `Staffing Risk Insights` card (zero employee PII); Doctor can Sign & Lock SOAP Notes, create Amendments, and issue Prescriptions, while Nurse receives `403 Forbidden` on signing/prescribing.
4. **Billing (`billing`):** Approve/deny pre-authorizations, submit claims (`CLM-YYYY-XXXX`), post payments, export reports.
5. **Patient (`patient`):** Confirm server-side `Patient.UserId` isolation on `/portal/*` and signed-only SOAP visit summaries.
6. **HRMS & Random Forest ML (`admin`):** Verify Dapper HRMS dashboards (`/hrms/*`), open `/hrms/ml-predictions` (`Accuracy 88.1%`, Confusion Matrix `44/3/7/30`, Department chart), test `Live Absenteeism Risk Predictor` with High/Low inputs, and run `.\ml-service\.venv\Scripts\python.exe -m pytest ml-service\tests -v` (`6` passed).
