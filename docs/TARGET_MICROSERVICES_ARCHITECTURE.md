# CareBridge Phase 2 Blueprint: Target Microservices Architecture & Database Plan

**Phase:** Phase 2 — Target Architecture, Service Boundaries, Database Ownership & Migration Strategy  
**Status:** Design Complete (Awaiting Approval Before Phase 3 Implementation)  
**Primary Reference:** [CAREBRIDGE_ARCHITECTURE_AUDIT_AND_IMPLEMENTATION_ROADMAP.md](../CAREBRIDGE_ARCHITECTURE_AUDIT_AND_IMPLEMENTATION_ROADMAP.md)

---

## 1. Approved Architectural Decisions (Locked for Implementation)

| # | Decision Area | Approved Strategy | Core Guardrails |
|---|---|---|---|
| **1** | **Clinical Domain Boundary** | Keep **Prescriptions inside `CareBridge.ClinicalService`** alongside Encounters, Vitals, and SOAP Notes | Separate internal sub-modules (`Encounters`, `Vitals`, `SoapNotes`, `Prescriptions`); avoid distributed transactions when signing a visit and issuing Rx |
| **2** | **Database Ownership** | **Stage A — Logical Per-Service Schemas & Contexts** inside existing `HealthcareManagementDb` | Preserve all 15 existing `dbo.*` tables, existing EF Core migrations, foreign keys, and Dapper HRMS repositories; zero destructive `DROP` changes |
| **3** | **Patient SOAP Visibility** | **Read-Only Signed Visit Summaries** for `Patient` role | Only `Status == Signed` notes returned; Draft/unsigned notes strictly hidden; `PatientId` resolved server-side from JWT `NameIdentifier` -> `Patients.UserId`; no edit/sign/delete |
| **4** | **Python ML Service** | Separate **Python 3.10+ (`ml-service/.venv`) FastAPI + scikit-learn + pandas + NumPy** | Train `RandomForestClassifier` on dummy CSV dataset for **Employee Absenteeism Prediction**; expose REST `/predict/batch` and `/metrics`; exclude `.venv/`, secrets, and generated artifacts from Git |

---

## 2. Target System Topology & Port Map

```mermaid
flowchart TB
    FE["React 19 + Vite 8 + Tailwind v4 Frontend (:5173)"]
    GW["CareBridge.Gateway — YARP Reverse Proxy (:5000)"]

    ID["1. CareBridge.IdentityService (:5101)\nEF Core 8 | Roles, Users, Settings, AuditLogs"]
    PAT["2. CareBridge.PatientService (:5102)\nEF Core 8 + Groq Vision | Patients, Insurance, AI Intake"]
    APPT["3. CareBridge.AppointmentService (:5103)\nEF Core 8 | Schedules, Appointments, Check-In"]
    CLIN["4. CareBridge.ClinicalService (:5104)\nEF Core 8 | Encounters, Vitals, SOAP Notes, Prescriptions"]
    BILL["5. CareBridge.BillingService (:5105)\nEF Core 8 | PreAuthorizations, Claims, Payments"]
    HRMS["6. CareBridge.HrmsService (:5106)\nDapper 2.1 + Groq AI | Employees, Attendance, Leaves, Salary, Payroll, AI Insights"]
    ML["7. CareBridge ML Service (:5107)\nPython FastAPI + scikit-learn RandomForest | Absenteeism Prediction"]

    DB[("SQL Server: HealthcareManagementDb\nStage A Logical Service Ownership")]

    FE -->|"VITE_API_BASE_URL=http://localhost:5000/api"| GW
    GW -->|"/api/auth/**, /api/users/**, /api/settings/**"| ID
    GW -->|"/api/patients/**, /api/ai-registration/**"| PAT
    GW -->|"/api/appointments/**"| APPT
    GW -->|"/api/encounters/**, /api/soap-notes/**, /api/prescriptions/**"| CLIN
    GW -->|"/api/preauthorizations/**, /api/claims/**, /api/billing/**"| BILL
    GW -->|"/api/employees/**, /api/hrms/**"| HRMS

    ID --> DB
    PAT --> DB
    APPT --> DB
    CLIN --> DB
    BILL --> DB
    HRMS --> DB
    HRMS -->|"Typed HttpClient REST"| ML
```

### Shared Building Blocks (`CareBridge.Shared`)
Keep shared libraries minimal (no heavy framework abstractions):
- `CareBridge.Shared.Security`: Shared JWT validation helper (`AddCareBridgeJwtAuthentication`), `UserRole` constants (`Admin`, `Doctor`, `Nurse`, `FrontDesk`, `BillingStaff`, `Patient`), `CorrelationIdMiddleware`, and `ExceptionHandlingMiddleware` (`{ statusCode, message, errors }`).
- `CareBridge.Shared.AI`: Existing `GroqChatClient` + `AiServiceSettings` configuration binding shared cleanly by `PatientService` (Intake OCR) and `HrmsService` (HR Insights Assistant).

---

## 3. Microservice Boundaries & Clean Internal Structure

To remain beginner-friendly for a trainee while following industry Clean Architecture, each .NET 8 microservice uses clear layered folders (`Domain/`, `Application/`, `Infrastructure/`, `Controllers/`) inside one cohesive web project (plus `CareBridge.Shared` references), avoiding 30+ tiny `.csproj` files while preserving strict dependency rules:

### 3.1 `CareBridge.IdentityService` (`:5101`, EF Core)
- **Owns:** Authentication, JWT issuance (`sub`, `role`, `username`), Admin User CRUD, 6-role definitions, Practice Settings, Audit Logs.
- **APIs:**
  - `POST /api/auth/login`, `GET /api/auth/me`
  - `GET/POST/PUT /api/users`, `PATCH /api/users/{id}/status` (`[Authorize(Roles = "Admin")]`)
  - `GET/PUT /api/settings/practice` (`Admin` write, `Doctor`/`Admin` read)

### 3.2 `CareBridge.PatientService` (`:5102`, EF Core + Groq AI)
- **Owns:** Patient Demographics, `PAT-YYYY-XXXX` generator, Duplicate detection, Insurance Details, Patient Portal `UserId` binding, Groq AI Document Extraction.
- **APIs:** Preserves all existing `/api/patients/*` & `/api/ai-registration/extract` routes, adds `GET /api/patients/me` (`[Authorize(Roles = "Patient")]`), `PATCH /api/patients/{id}/status` (`Admin`, `FrontDesk`), and `GET /api/patients/{id}/summary` (`FrontDesk`, `Doctor`, `Nurse`, `Admin`, `BillingStaff` subset).

### 3.3 `CareBridge.AppointmentService` (`:5103`, EF Core)
- **Owns:** Provider availability slots, Appointment booking/rescheduling/cancellation, Check-In handoff.
- **APIs:**
  - `GET/POST /api/appointments`
  - `GET /api/appointments/my` (`Patient` — filtered by JWT `UserId` -> `PatientId`; `Doctor` — filtered by JWT `UserId`)
  - `PUT /api/appointments/{id}/reschedule`
  - `PATCH /api/appointments/{id}/status` (`Scheduled -> CheckedIn -> Completed | Cancelled | NoShow`)
  - `GET /api/appointments/slots` (available time slots per doctor & date)

### 3.4 `CareBridge.ClinicalService` (`:5104`, EF Core — Consolidated Clinical Boundary)
Internally separated into 4 focused sub-modules (`Modules/Encounters`, `Modules/Vitals`, `Modules/SoapNotes`, `Modules/Prescriptions`):
- **`Encounters` Module:** Worklist, visit type (`Annual wellness`, `Office visit`, `Follow-up`, `Acute visit`, `Telehealth`), visit state (`Open`, `Roomed`, `InProgress`, `Completed`), links to `PatientId`, `AppointmentId`, `ProviderUserId`.
- **`Vitals` Module:** Rooming measurements (`BloodPressure`, `HeartRate`, `TemperatureF`, `RespiratoryRate`, `Spo2Percent`, `HeightCm`, `WeightKg`, `RecordedByUserId`, `RecordedAtUtc`) — writable by `Nurse` and `Doctor`.
- **`SoapNotes` Module:** Structured `Subjective`, `Objective`, `Assessment`, `Plan`, `AllergiesReviewed`, `MedicationReconciliation`, `FollowUpTimeframe`, `VisitDisposition`, `Status` (`Draft` / `Signed`), `IsLocked`, `SignedByUserId`, `SignedAtUtc`, plus append-only `SoapNoteAmendments` once locked.
- **`Prescriptions` Module:** `MedicationName`, `Dosage`, `Directions`, `Frequency`, `Duration`, `PharmacyName`, `Status` (`Pending`, `Sent`, `Dispensed`, `Cancelled`), `PrescribedByUserId`.

### 3.5 `CareBridge.BillingService` (`:5105`, EF Core)
- **Owns:** Existing `PreAuthorizations` (upgraded from `Pending`-only to `Pending -> Approved | Denied`), `PreAuthorizationDocuments` (`App_Data/uploads`), `Claims` (`CLM-YYYY-XXXX`), `Payments`, `Denials`.
- **APIs:** Preserves `/api/preauthorizations/*`, adds `PUT /api/preauthorizations/{id}/approve|deny`, `GET/POST /api/claims`, `POST /api/claims/{id}/payments`, `PUT /api/claims/{id}/deny`, `GET /api/billing/summary`, `GET /api/billing/my-statements` (`Patient` read-only).

### 3.6 `CareBridge.HrmsService` (`:5106`, Dapper 2.1.100 + Groq AI)
- **Owns:** Complete existing HRMS (`Employees`, `Attendance`, `Leaves`, `SalarySetup`, `Payroll`, `Payslips`, `HrmsDashboard`, `HrmsAiAssistantService`) + `Holidays` CRUD UI/API + ML Prediction proxy client (`AbsenteeismPredictionController`).
- **ORM Guarantee:** **100% Dapper 2.1.100** (`IDbConnectionFactory`, `SqlConnectionFactory`, `DapperTypeHandlers`, `HrmsDbSeeder`) preserved untouched in behavior.

### 3.7 `ml-service` (`:5107`, Python FastAPI)
- **Owns:** Training pipeline (`train_model.py`), synthetic CSV dataset (`data/hrms_absenteeism_dataset.csv`), serialized `RandomForestClassifier` pipeline (`models/absenteeism_rf_v1.joblib`), and FastAPI endpoints (`GET /health`, `GET /metrics`, `POST /predict/batch`).

---

## 4. Patient Role SOAP Visit Summary Security Model (Decision 3)

```mermaid
flowchart LR
    P["Patient JWT Token\n(Claim: sub = UserId, role = Patient)"] --> API["ClinicalService\nGET /api/soap-notes/my-summaries"]
    API -->|"1. Resolve PatientId via PatientService\nWHERE UserId = @JwtUserId"| PAT{"Patient Found?"}
    PAT -->|No| F403["403 Forbidden / 404"]
    PAT -->|Yes| Q["2. Query Encounters JOIN SoapNotes\nWHERE PatientId = @ResolvedPatientId\nAND SoapNotes.Status = 'Signed'"]
    Q --> DTO["3. Project PatientVisitSummaryDto\n(Excludes Drafts, Internal Staff Notes, Admin Audit Logs)"]
```

### Strict Controls Enforced
1. **No Frontend `patientId` Trust:** Patient endpoints (`GET /api/soap-notes/my-summaries`, `GET /api/soap-notes/my-summaries/{encounterId}`) ignore any query/body `patientId` override; ownership comes exclusively from validated JWT `ClaimTypes.NameIdentifier`.
2. **Draft Suppression:** SQL predicate enforces `Status = 'Signed' AND IsLocked = 1`. Unsigned or Draft notes return `404` / empty to Patients.
3. **Minimal Clinical Projection (`PatientVisitSummaryDto`):** Exposes `EncounterDate`, `VisitType`, `ProviderName`, `SignedAtUtc`, `AssessmentSummary`, `PlanInstructions`, `FollowUpTimeframe`, `VisitDisposition`, and linked `VitalsSummary` / `Prescriptions`. Internal rooming tasks, draft scratch history, and raw provider-to-provider audit comments stay restricted to `Doctor` / `Nurse`.
4. **No Patient Mutations:** `POST`, `PUT`, `PATCH`, `DELETE` endpoints on Encounters, Vitals, SOAP Notes, and Prescriptions carry `[Authorize(Roles = "Doctor")]` or `[Authorize(Roles = "Doctor,Nurse")]` — never `Patient`.

---

## 5. Stage A Database Ownership, Migration Plan & Impact Analysis (Decision 2)

### 5.1 Logical Schema Ownership Inside `HealthcareManagementDb`

| Service | Existing `dbo.*` Tables Preserved (Zero Rename/Drop) | New Tables / Columns (Additive Migrations Only) | Data Access Engine |
|---|---|---|---|
| **IdentityService** | `dbo.Roles`, `dbo.Users` | Seed `Nurse` & `BillingStaff` roles in `dbo.Roles`; New `auth.AuditLogs`, `auth.PracticeSettings` | EF Core 8 |
| **PatientService** | `dbo.Patients`, `dbo.InsuranceDetails` | Add `Status` (`Active`/`Follow-up`/`Inactive`, default `'Active'`) & nullable unique `UserId` to `dbo.Patients` | EF Core 8 |
| **AppointmentService** | *(New)* | `appt.Appointments`, `appt.DoctorSchedules` | EF Core 8 |
| **ClinicalService** | *(New)* | `clinical.Encounters`, `clinical.Vitals`, `clinical.SoapNotes`, `clinical.SoapNoteAmendments`, `clinical.Prescriptions` | EF Core 8 |
| **BillingService** | `dbo.PreAuthorizations`, `dbo.PreAuthorizationDocuments` | Expand `Status` values (`Pending`, `Approved`, `Denied`); New `billing.Claims`, `billing.Payments` | EF Core 8 |
| **HrmsService** | `dbo.Departments`, `dbo.Employees`, `dbo.Holidays`, `dbo.AttendanceRecords`, `dbo.LeaveRequests`, `dbo.SalaryConfigurations`, `dbo.SalaryComponents`, `dbo.PayrollRuns`, `dbo.Payslips` | Optional `hrms.AbsenteeismPredictions` (Phase 12); existing 9 HRMS tables untouched | **Dapper 2.1.100** |

### 5.2 Non-Destructive Database Migration Plan (Step-by-Step)
1. **Preserve Existing Migrations History:** Never edit or remove `20261205140321_InitialCreate` or `20261213153431_AddHrmsFoundation` in `__EFMigrationsHistory`. Existing `dbo.*` tables keep their names and constraints so current SQL scripts (`Database/Scripts/01_HRMS_Tables.sql`, `02_HRMS_Indexes.sql`) remain valid.
2. **Separate EF Migration History Tables for New Service Schemas:** Configure each new microservice's `DbContext` with `.HasDefaultSchema("<service>")` and `.MigrationsHistoryTable("__EFMigrationsHistory_<Service>", "<service>")` so services evolve schemas independently inside `HealthcareManagementDb` without migration collisions.
3. **Additive-Only `dbo.Patients` & `dbo.Roles` Updates:**
   - Insert `Nurse` (`5`) and `BillingStaff` (`6`) idempotently into `dbo.Roles` during `IdentityService` seeding.
   - Add `Status` (nullable/default `'Active'`) and nullable `UserId` (filtered unique index `WHERE UserId IS NOT NULL`) to `dbo.Patients` via one additive migration (`UpgradePatientsForPortal`) — zero existing patient rows lost.
4. **Preserve Cross-Domain Foreign Keys During Stage A:**
   - `dbo.Employees.UserId -> dbo.Users.Id` (`SetNull`), `dbo.LeaveRequests.ReviewedByUserId -> dbo.Users.Id` (`SetNull`), `dbo.PayrollRuns.ProcessedByUserId -> dbo.Users.Id` (`SetNull`), and `dbo.PreAuthorizations.PatientId -> dbo.Patients.Id` (`Restrict`) remain intact on SQL Server during Stage A.
   - New service tables (`appt.Appointments`, `clinical.Encounters`, `billing.Claims`) store **logical IDs** (`PatientId`, `DoctorUserId`, `EncounterId`) plus cached display snapshots (`PatientCode`, `ProviderName`) so Stage B database splitting later needs zero FK rewrites!

### 5.3 Impact Analysis on Existing Modules

| Existing Module | Impact During Stage A | Mitigation Strategy |
|---|---|---|
| **Auth & Login (`frontdesk`, `admin`)** | `DbSeeder` adds 2 roles (`Nurse`, `BillingStaff`) + demo accounts | Existing `frontdesk` & `admin` credentials and JWT claim keys stay 100% identical |
| **Manual & AI Patient Registration** | `dbo.Patients` gains `Status` (default `'Active'`) and `UserId` (nullable) | Existing `CreatePatientDto` defaults `Status = Active` and `UserId = null`; zero UI breakage |
| **Pre-Authorization (`PA-YYYY-XXXX`)** | Moves from monolith into `BillingService`; gains `Approve`/`Deny` status | Reads `dbo.PreAuthorizations` & `dbo.InsuranceDetails` safely; keeps `App_Data/uploads` volume shared or copied cleanly |
| **All 7 HRMS Modules (Dapper)** | Hosted in `HrmsService` behind YARP; zero table/column changes to the 9 HRMS tables | Same SQL Server queries (`dbo.Employees`, `dbo.AttendanceRecords`, etc.), `DapperTypeHandlers`, and `HrmsDbSeeder` run identically |
| **Groq AI (Front Desk + HRMS)** | Shared via `CareBridge.Shared.AI` (`GroqChatClient`) | Same `AiServiceSettings` / `GROQ_API_KEY` config and JSON contracts preserved |

### 5.4 Future Stage B Path (Independent Physical Databases)
When ready to move beyond Stage A into independent SQL Server databases (`CareBridge_IdentityDb`, `CareBridge_PatientDb`, `CareBridge_AppointmentDb`, `CareBridge_ClinicalDb`, `CareBridge_BillingDb`, `CareBridge_HrmsDb`):
1. Drop the 4 legacy cross-domain FKs (`Employees.UserId`, `LeaveRequests.ReviewedByUserId`, `PayrollRuns.ProcessedByUserId`, `PreAuthorizations.PatientId`), keeping those columns as indexed integer IDs validated over REST.
2. Backfill display name columns (`ReviewedByName`, `ProcessedByName`) on legacy rows.
3. Export/import each logical schema into its own SQL Server database and update each service's `ConnectionStrings:DefaultConnection`.

---

## 6. Inter-Service REST Communication & YARP Gateway Contract

1. **Gateway (`CareBridge.Gateway`):** Runs on `http://localhost:5000`; `frontend/.env` switches from `http://localhost:5122/api` to `http://localhost:5000/api`.
2. **Header Propagation:**
   - Gateway generates `X-Correlation-Id` if missing and forwards `Authorization: Bearer <jwt>`.
   - Gateway enforces `AddRateLimiter` on `/api/auth/login` and AI endpoints (`/api/ai-registration/*`, `/api/hrms/dashboard/ai-insights`).
3. **Inter-Service REST Calls (Typed `HttpClient` + `10s` Timeout):**
   - `AppointmentService` -> `PatientService`: verify `PatientId` exists & fetch summary (`GET /api/patients/{id}`) + `IdentityService` (`GET /api/users/{id}` for Doctor role verification).
   - `ClinicalService` -> `AppointmentService` & `PatientService`: verify appointment & resolve `Patient.UserId` for Patient Portal `my-summaries`.
   - `BillingService` -> `PatientService` & `ClinicalService`: verify patient/encounter & snapshot codes for new Claims.
   - `HrmsService` -> `ml-service` (Python FastAPI `:5107`): `POST /predict/batch` and `GET /metrics` (`45s` timeout + clean `503` fallback if ML service is offline).

---

## 7. Python ML Service Plan & Repository Hygiene (Decision 4)

- **Folder:** `ml-service/` at repository root (completely separate from `backend/`).
- **Files Planned (Phase 12):**
  - `ml-service/requirements.txt` (pinned `fastapi`, `uvicorn`, `scikit-learn`, `pandas`, `numpy`, `joblib`)
  - `ml-service/data/hrms_absenteeism_dataset.csv` (dummy CSV training/evaluation dataset)
  - `ml-service/train_model.py` (80/20 stratified train/test split, `RandomForestClassifier`, saves `.joblib` + `model_metrics.json`)
  - `ml-service/app.py` (FastAPI inference & metrics server)
- **`.gitignore` Additions Required Before Creating `.venv` (Phase 12):**
  - Add `.venv/`, `ml-service/.venv/`, `__pycache__/`, `*.pyc`, `*.pyo`, `ml-service/models/*.joblib` so virtual environments and binary artifacts are never committed to Git.

---

## 8. Codebase Compatibility, Unresolved Risks & Phase Order Verification

1. **Compatibility Verified:** Current Clean Architecture (`Application` has zero EF Core/Dapper references, `Infrastructure` already isolates Dapper HRMS and EF Core Healthcare, and `GroqChatClient` is already shared) maps **directly** into Stage A microservices without rewriting working modules.
2. **Unresolved Risks Requiring Attention Before Execution:**
   - **Python Runtime Missing on Machine/Sandbox:** `python --version` returned no installed Python executable during inspection. Python 3.10+/3.11 must be installed and verified locally before Phase 12.
   - **`.gitignore` Needs `.venv/` & `*.joblib` Entries:** Currently absent in `.gitignore`; must be added prior to Phase 12 virtual environment setup.
   - **Shared `App_Data/uploads` Access:** When `BillingService` splits out from the monolith in Phase 9, file upload/download paths must point consistently to the configured storage path.
3. **15-Phase Dependency Verification:**
   - Phases `1 -> 2 -> 3 -> 4` establish Audit, Target Blueprint, 6-Role Identity, and YARP Gateway first.
   - Phases `5` (`Patients`) and `10` (`HRMS Extract`) branch safely after Phase 4 without blocking each other.
   - Clinical workflows follow strict clinical data dependencies: `5 (Patients) -> 6 (Appointments) -> 7 (Encounters, Vitals & SOAP) -> 8 (Prescriptions inside ClinicalService) -> 9 (Claims & Billing)`.
   - AI/ML (`11`, `12`) feeds into `13 (Role Dashboards & Recharts)`, followed by `14 (Automated Testing & Security Review)` and `15 (Full E2E & Demo Prep)`.
   - **Dependency order confirmed valid with zero circular dependencies.**

---

**Next Step:** Review this Phase 2 blueprint and approve proceeding to **Phase 3 (Identity Service, Six-Role RBAC & Admin User Management)**.
