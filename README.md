# CareBridge Healthcare & HRMS Management System

A full-stack **Healthcare & HRMS Management Application** built on a **7-host ASP.NET Core (.NET 8) Microservices Architecture** behind a **YARP (`2.1.0`) API Gateway**, a **Hybrid ORM data layer (Entity Framework Core 8 + Dapper 2.1.100)**, **Microsoft SQL Server (`HealthcareManagementDb`)**, and a **React 19 (Vite 8 + Tailwind CSS v4)** multi-role clinical and administrative workspace.

This `README.md` is the **single living documentation** for CareBridge and reflects the completed, verified microservices architecture.

---

## Microservices & API Gateway Architecture

All client traffic enters through **CareBridge.ApiGateway (`:5000`)**, which validates JWT tokens, enforces boundary rate limits and authorization policies, strips spoofed client identity headers (`X-Internal-Service-Key`, `X-User-Id`, `X-User-Role`), attaches `X-Correlation-Id`, and routes requests to **6 independently runnable domain microservices (`:5101`–`:5106`)**. The legacy monolithic host (`HealthcareManagement.API`, `HealthcareManagement.Application`, `HealthcareManagement.Domain`, `HealthcareManagement.Infrastructure`) has been completely retired.

```mermaid
flowchart TB
    FE["React 19 + Vite 8 Frontend (:5173)\nVITE_API_BASE_URL=http://localhost:5000/api"]
    GW["CareBridge.ApiGateway (:5000)\nYARP Reverse Proxy | JWT | CORS | Rate Limit | Correlation ID"]

    ID["CareBridge.IdentityService (:5101)\nEF Core 8 | Auth, 6 Roles, Users, Providers, PracticeSettings, AuditLogs"]
    PAT["CareBridge.PatientService (:5102)\nEF Core 8 + Groq AI | Patients, PAT-YYYY-XXXX, Portal Me, AI Intake"]
    APPT["CareBridge.AppointmentService (:5103)\nEF Core 8 + Typed HTTP | Appointments, Doctor Schedules, Slots"]
    CLIN["CareBridge.ClinicalService (:5104)\nEF Core 8 + Typed HTTP | Encounters, Vitals, SOAP Sign/Amend, Prescriptions"]
    BILL["CareBridge.BillingService (:5105)\nEF Core 8 + Typed HTTP | Pre-Auths, Claims, Payments, Statements"]
    HRMS["CareBridge.HrmsService (:5106)\nDapper 2.1.100 + Groq AI | Employees, Attendance, Leaves, Salary, Payroll, PDF Payslips"]
    ML["Python FastAPI ML Service (:5107) — Future Planned Enhancement\nEmployee Absenteeism Prediction"]

    DB[("Microsoft SQL Server: HealthcareManagementDb\nStage A Logical Schemas: dbo, auth, appt, clinical, billing")]

    FE -->|"All REST calls"| GW
    GW -->|"/api/auth/**, /api/users/**, /api/settings/**, /api/providers"| ID
    GW -->|"/api/patients/**, /api/ai-registration/**, /api/dashboard/**"| PAT
    GW -->|"/api/appointments/**"| APPT
    GW -->|"/api/encounters/**, /api/vitals/**, /api/soap-notes/**, /api/prescriptions/**"| CLIN
    GW -->|"/api/preauthorizations/**, /api/claims/**, /api/billing/**"| BILL
    GW -->|"/api/employees/**, /api/hrms/**"| HRMS

    APPT -.->|"X-Internal-Service-Key"| PAT
    APPT -.->|"X-Internal-Service-Key"| ID
    CLIN -.->|"X-Internal-Service-Key"| PAT
    CLIN -.->|"X-Internal-Service-Key"| APPT
    BILL -.->|"X-Internal-Service-Key"| PAT
    BILL -.->|"X-Internal-Service-Key"| CLIN

    ID --> DB
    PAT --> DB
    APPT --> DB
    CLIN --> DB
    BILL --> DB
    HRMS --> DB
    HRMS -.->|"Planned"| ML
```

### Service Registry & Port Map

| Project | Port | ORM / AI | Responsibilities & Swagger |
|---|---:|---|---|
| **CareBridge.Shared** | Library | — | Shared JWT auth extension, Swagger bearer config, `CorrelationIdMiddleware`, `ExceptionHandlingMiddleware`, `InternalServiceAuthFilter`, `InternalServiceHeaderHandler`, shared exception hierarchy, and `GroqChatClient`. |
| **CareBridge.ApiGateway** | `5000` (`7000` HTTPS) | YARP `2.1.0` | Central gateway; CORS (`:5173`, `:4173`), JWT validation, route policies (`AuthenticatedUser`, `AdminOnly`, `AdminOrDoctor`), per-IP rate limiting (`auth-limiter`, `ai-limiter`, global), `X-Correlation-Id`, spoofed header stripping, JSON `503` downstream error handling, and **centralized Swagger UI** (`/swagger`, aggregating all 6 microservice OpenAPI definitions via `/swagger-docs/*`). |
| **CareBridge.IdentityService** | `5101` (`7101` HTTPS) | EF Core 8 | Auth (`/api/auth/login`, `/me`), 6-role RBAC, Admin User & Audit Log management (`/api/users/**`), Practice Settings (`/api/settings/practice`), provider directory (`/api/providers`), internal `/api/internal/identity/**`. Swagger: `http://localhost:5101/swagger`. |
| **CareBridge.PatientService** | `5102` (`7102` HTTPS) | EF Core 8 + Groq AI | Patient demographics, `PAT-YYYY-XXXX`, status workflow, `Patient.UserId` ownership (`GET /api/patients/me`), Front Desk dashboard (`/api/dashboard/frontdesk`), Groq AI intake (`/api/ai-registration/extract`), internal `/api/internal/patients/**`. Swagger: `http://localhost:5102/swagger`. |
| **CareBridge.AppointmentService** | `5103` (`7103` HTTPS) | EF Core 8 | Appointments (`APT-YYYY-XXXX`), doctor schedules & open time slots (`/api/appointments/slots`, `/schedules`), status lifecycle (`Scheduled`, `CheckedIn`, `Completed`, `Cancelled`, `NoShow`), patient/provider verification via internal HTTP clients. Swagger: `http://localhost:5103/swagger`. |
| **CareBridge.ClinicalService** | `5104` (`7104` HTTPS) | EF Core 8 | Consolidated clinical domain: Encounters (`ENC-YYYY-XXXX`), Vitals (`/api/vitals/**`), SOAP Notes (`/api/soap-notes/**` — Draft, Doctor-only Sign & Lock, immutable Amendments, Patient read-only `/my-summaries` excluding drafts), Doctor-only Prescriptions (`RX-YYYY-XXXX`). Swagger: `http://localhost:5104/swagger`. |
| **CareBridge.BillingService** | `5105` (`7105` HTTPS) | EF Core 8 | Pre-Authorizations (`PA-YYYY-XXXX`, Approve/Deny, file attachments outside web root), Insurance Claims (`CLM-YYYY-XXXX`), Payment posting & denials (`/api/claims/{id}/payments`), billing summary, Patient `/api/billing/my-statements`. Swagger: `http://localhost:5105/swagger`. |
| **CareBridge.HrmsService** | `5106` (`7106` HTTPS) | Dapper `2.1.100` + Groq AI | All 7 HRMS modules extracted cleanly with `SqlConnectionFactory`, `DapperTypeHandlers`, `PayrollCalculator`, A4 `%PDF-1.4` Payslip generator, and Groq AI HR Insights Assistant (`POST /api/hrms/dashboard/ai-insights`). Swagger: `http://localhost:5106/swagger`. |

---

## Six Functional Roles & Backend RBAC Matrix

Authorization is enforced both at the YARP Gateway boundary and inside every downstream microservice controller using signed JWT claims (`NameIdentifier`, `Role`):

| Role | Workspace Home | Modules & Permissions |
|---|---|---|
| **Admin** | `/hrms/dashboard` & `/care/dashboard` | Full HRMS Admin suite (`/hrms/employees`, `attendance`, `leaves`, `salary-setup`, `payroll`, `ai-insights`), User & Role Management (`/hrms/users`, Audit Logs, Last-Admin guard), Practice Settings (`/hrms/settings`), Healthcare oversight (`/care/dashboard`, `patients`, `appointments`, `encounters`, `soap-notes`, `prescriptions`, `claims`, `reports`). |
| **FrontDesk** | `/frontdesk/dashboard` | Front Desk Dashboard, Manual & Groq AI Patient Registration, Patient Demographics & Editing, Appointment Scheduling & Check-In (`/frontdesk/appointments`), and Pre-Authorization Submission & Document Upload (`/frontdesk/preauthorization`). |
| **Doctor** | `/care/dashboard` | Physician Workspace: assigned patients, appointments, encounters & vitals, SOAP Draft editing, **Doctor-only SOAP Sign & Lock** + **Amendments**, **Doctor-only Prescriptions** (`/care/prescriptions`), read-only Practice Profile (`/care/settings`). |
| **Nurse** | `/care/dashboard` | Nursing & Vitals Workspace: patients, appointments, Encounters & Vitals recording, SOAP Draft preparation, view prescriptions; **blocked (`403`)** from signing/amending SOAP notes or creating prescriptions. |
| **BillingStaff** | `/care/dashboard` | Revenue Cycle Workspace: Claims management, payment posting, claim denial, Pre-Authorization approval/denial (`/care/claims`), financial & operational reports (`/care/reports`). |
| **Patient** | `/portal/dashboard` | Patient Portal (identity strictly resolved server-side via JWT `NameIdentifier` -> `Patient.UserId`): own profile (`/portal/profile`), own appointments, **Signed/Finalized SOAP Visit Summaries only** (`/portal/visit-summaries` — drafts excluded), own prescriptions, and billing statements. |

---

## Database Strategy (Stage A — Single Physical DB, Logical Ownership)

- **Physical Database:** `HealthcareManagementDb` on Microsoft SQL Server.
- **Logical Schemas & Migration Histories:**
  - `dbo.*` (Preserved shared Healthcare & HRMS tables: `Roles`, `Users`, `Patients`, `InsuranceDetails`, `PreAuthorizations`, `PreAuthorizationDocuments`, `Departments`, `Employees`, `Holidays`, `AttendanceRecords`, `LeaveRequests`, `SalaryConfigurations`, `SalaryComponents`, `PayrollRuns`, `Payslips`, plus additive `Patients.Status` & `Patients.UserId` columns).
  - `auth.*` (`IdentityService`: `auth.AuditLogs`, `auth.PracticeSettings`).
  - `appt.*` (`AppointmentService`: `appt.Appointments`, `appt.DoctorSchedules` via `InitialAppointmentSchema`, `__EFMigrationsHistory_Appointment`).
  - `clinical.*` (`ClinicalService`: `clinical.Encounters`, `clinical.Vitals`, `clinical.SoapNotes`, `clinical.SoapNoteAmendments`, `clinical.Prescriptions` via `InitialClinicalSchema`, `__EFMigrationsHistory_Clinical`).
  - `billing.*` (`BillingService`: `billing.Claims`, `billing.ClaimPayments` via `InitialBillingSchema`, `__EFMigrationsHistory_Billing`).
- **Dapper Isolation:** `CareBridge.HrmsService` runs parameterized T-SQL and explicit `SqlTransaction` blocks via `Dapper 2.1.100` against `dbo.*` HRMS tables without EF Core runtime overhead.

---

## Technology Stack

| Layer | Technologies |
|---|---|
| **API Gateway** | ASP.NET Core (.NET 8), YARP Reverse Proxy (`2.1.0`), Built-in IP Rate Limiting (`Microsoft.AspNetCore.RateLimiting`), JWT Bearer Validation |
| **Shared Library** | `CareBridge.Shared` (JWT setup, Swagger security extension, `CorrelationIdMiddleware`, `ExceptionHandlingMiddleware`, `InternalServiceAuthFilter`, `InternalServiceHeaderHandler`, `GroqChatClient`) |
| **Backend Microservices** | C#, ASP.NET Core Web API (.NET 8), Entity Framework Core 8, Dapper `2.1.100`, BCrypt.Net-Next, Swashbuckle OpenAPI (`6.6.2`), Groq REST API |
| **Frontend** | React 19, Vite 8, JavaScript, React Router DOM 7, Axios, React Hook Form, Tailwind CSS v4, Lucide React, Recharts |
| **Database** | Microsoft SQL Server (`HealthcareManagementDb`) |

---

## Folder Structure

```text
CareBridge/
├── backend/
│   ├── HealthcareManagement.sln
│   ├── CareBridge.Shared/                 # Shared JWT, Swagger, Middleware, Exceptions, Internal Auth, GroqChatClient
│   ├── CareBridge.ApiGateway/             # YARP Reverse Proxy (:5000) — clusters, auth policies, rate limiting, CORS, 503 handler
│   ├── CareBridge.IdentityService/        # Standalone Microservice (:5101) — Auth, 6 Roles, Users, Providers, PracticeSettings, AuditLogs
│   ├── CareBridge.PatientService/         # Standalone Microservice (:5102) — Patients, Portal Me, FrontDesk Dashboard, Groq AI Intake
│   ├── CareBridge.AppointmentService/     # Standalone Microservice (:5103) — Appointments, DoctorSchedules, Slots, Metrics
│   ├── CareBridge.ClinicalService/        # Standalone Microservice (:5104) — Encounters, Vitals, SOAP Notes, Amendments, Prescriptions
│   ├── CareBridge.BillingService/         # Standalone Microservice (:5105) — PreAuthorizations, Claims, ClaimPayments, Patient Statements
│   ├── CareBridge.HrmsService/            # Standalone Microservice (:5106) — Dapper 2.1.100 7-Module HRMS, PDF Payslips, Groq AI Insights
│   └── App_Data/uploads/                  # Supporting pre-authorization attachment storage outside web root
├── frontend/
│   ├── src/
│   │   ├── components/                    # common/, forms/, hrms/, layout/
│   │   ├── context/                       # AuthContext, ToastContext
│   │   ├── hooks/                         # useToast, useDebounce
│   │   ├── layouts/                       # FrontDeskLayout, HRMSLayout, CareWorkspaceLayout
│   │   ├── pages/
│   │   │   ├── auth/                      # Login.jsx
│   │   │   ├── frontdesk/                 # Dashboard, PatientRegistration, AIRegistration, PatientList/Details/Edit, PreAuthorization
│   │   │   ├── hrms/                      # HRMSDashboard, Employee*, Attendance, LeaveRequests, SalarySetup, Payroll*, Payslip*, UserManagement, PracticeSettings
│   │   │   ├── care/                      # CareDashboard, CarePatientsPage, AppointmentsPage, EncountersPage, SoapNotesPage, PrescriptionsPage, ClaimsBillingPage, ReportsPage, PracticeProfileView
│   │   │   └── portal/                    # PatientPortalPages.jsx (Dashboard, Profile, Appointments, Signed Visit Summaries, Prescriptions, Statements)
│   │   ├── routes/                        # AppRoutes.jsx (6-role route guards)
│   │   ├── services/                      # api.js (:5000/api), authService, identityService, patientService, appointmentService, clinicalService, billingService, preAuthorizationService, employeeService, hrmsService
│   │   └── utils/                         # dateUtils.js, validationRules.js
│   ├── .env                               # VITE_API_BASE_URL=http://localhost:5000/api
│   └── package.json
├── Database/
│   ├── Scripts/                           # 01_HRMS_Tables.sql, 02_HRMS_Indexes.sql
│   └── README.md
├── docs/                                  # Technical documentation & sample intake artifacts
├── .gitignore
└── README.md                              # Single living project documentation
```

---

## Setup & Running Locally

### 1. Configure Local Secrets (Never Commit Secrets to Git)
`JwtSettings:SecretKey` (32+ characters) and `InternalServiceAuth:ApiKey` are kept empty in committed `appsettings.json` files. Configure identical matching keys across all 7 ASP.NET Core hosts via `.NET User Secrets`:

```powershell
$jwt = "<your-32-plus-char-jwt-signing-secret>"
$internal = "<your-internal-service-key>"
$projects = @(
  "backend\CareBridge.ApiGateway",
  "backend\CareBridge.IdentityService",
  "backend\CareBridge.PatientService",
  "backend\CareBridge.AppointmentService",
  "backend\CareBridge.ClinicalService",
  "backend\CareBridge.BillingService",
  "backend\CareBridge.HrmsService"
)
foreach ($p in $projects) {
  dotnet user-secrets set "JwtSettings:SecretKey" $jwt --project $p
  if ($p -ne "backend\CareBridge.ApiGateway") {
    dotnet user-secrets set "InternalServiceAuth:ApiKey" $internal --project $p
  }
}
```

*(Optional Groq AI key for PatientService AI Intake and HrmsService AI Insights: set `"AiServiceSettings:ApiKey"` on `CareBridge.PatientService` and `CareBridge.HrmsService`.)*

### 2. Restore & Build Backend Solution
```powershell
dotnet restore backend\HealthcareManagement.sln
dotnet build backend\HealthcareManagement.sln
```
Schemas, EF Core migrations, and idempotent seed records apply automatically on service startup.

### 3. Start All 7 Microservices & Gateway

#### Option A: Visual Studio (Multiple Startup Projects — Auto-Launches Swagger UI)
1. Open `backend\HealthcareManagement.sln` in Visual Studio.
2. Right-click the solution -> **Configure Startup Projects...** -> choose **Multiple startup projects**.
3. Set Action = **Start** (with the default `http` profile) for all 7 executable projects:
   - `CareBridge.IdentityService`
   - `CareBridge.PatientService`
   - `CareBridge.AppointmentService`
   - `CareBridge.ClinicalService`
   - `CareBridge.BillingService`
   - `CareBridge.HrmsService`
   - `CareBridge.ApiGateway`
   *(Leave `CareBridge.Shared` as **None** because it is a class library.)*
4. Press **F5** (or **Ctrl+F5**). Every project has `"launchBrowser": true` and `"launchUrl": "swagger"` for both `http` and `https` Development profiles, so Swagger UI opens automatically for every host:

| Project | HTTP Swagger UI URL | HTTPS Swagger UI URL | OpenAPI JSON Endpoint |
|---|---|---|---|
| **CareBridge.ApiGateway (Centralized)** | `http://localhost:5000/swagger` | `https://localhost:7000/swagger` | `http://localhost:5000/swagger/v1/swagger.json` (+ `/swagger-docs/{service}/swagger.json`) |
| **CareBridge.IdentityService** | `http://localhost:5101/swagger` | `https://localhost:7101/swagger` | `http://localhost:5101/swagger/v1/swagger.json` |
| **CareBridge.PatientService** | `http://localhost:5102/swagger` | `https://localhost:7102/swagger` | `http://localhost:5102/swagger/v1/swagger.json` |
| **CareBridge.AppointmentService** | `http://localhost:5103/swagger` | `https://localhost:7103/swagger` | `http://localhost:5103/swagger/v1/swagger.json` |
| **CareBridge.ClinicalService** | `http://localhost:5104/swagger` | `https://localhost:7104/swagger` | `http://localhost:5104/swagger/v1/swagger.json` |
| **CareBridge.BillingService** | `http://localhost:5105/swagger` | `https://localhost:7105/swagger` | `http://localhost:5105/swagger/v1/swagger.json` |
| **CareBridge.HrmsService** | `http://localhost:5106/swagger` | `https://localhost:7106/swagger` | `http://localhost:5106/swagger/v1/swagger.json` |

#### Option B: Command Line Terminals
Run each executable project with `--launch-profile http`:

```powershell
dotnet run --project backend\CareBridge.IdentityService --launch-profile http
dotnet run --project backend\CareBridge.PatientService --launch-profile http
dotnet run --project backend\CareBridge.AppointmentService --launch-profile http
dotnet run --project backend\CareBridge.ClinicalService --launch-profile http
dotnet run --project backend\CareBridge.BillingService --launch-profile http
dotnet run --project backend\CareBridge.HrmsService --launch-profile http
dotnet run --project backend\CareBridge.ApiGateway --launch-profile http
```

### 4. Start React Frontend (`http://localhost:5173`)
```powershell
cd frontend
npm install
npm run dev
```

---

## Development Login Credentials

`IdentitySeeder.SeedAsync` (`IdentityService :5101`) idempotently seeds all six roles, default `PracticeSettings`, and development accounts (override passwords via `DEV_ADMIN_PASSWORD`, `DEV_DOCTOR_PASSWORD`, `DEV_NURSE_PASSWORD`, `DEV_BILLING_PASSWORD`, `DEV_PATIENT_PASSWORD`):

| Role | Username | Email | Password | Home Route | Status |
|---|---|---|---|---|---|
| **Admin** | `admin` | `admin@healthcare.local` | `Admin@123` | `/hrms/dashboard` | Operational |
| **FrontDesk** | `frontdesk` | `frontdesk@healthcare.local` | `FrontDesk@123` | `/frontdesk/dashboard` | Operational |
| **Doctor** | `doctor` | `doctor@healthcare.local` | `Doctor@123` | `/care/dashboard` | Operational |
| **Nurse** | `nurse` | `nurse@healthcare.local` | `Nurse@123` | `/care/dashboard` | Operational |
| **BillingStaff** | `billing` | `billing@healthcare.local` | `Billing@123` | `/care/dashboard` | Operational |
| **Patient** | `patient` | `patient@healthcare.local` | `Patient@123` | `/portal/dashboard` | Operational |

---

## Verification & Testing Status

- **Backend Solution Build:** All 8 projects in `backend/HealthcareManagement.sln` build cleanly with `0` warnings and `0` errors.
- **Comment-Free Compliance Scan:** `238` project-owned `.cs`, `.js`, and `.jsx` files scanned (excluding build artifacts and generated migrations) with zero comments found.
- **Frontend Lint & Build:** `oxlint` passed (`0` errors across `77` files); `vite build` succeeded cleanly.
- **7-Service API, Swagger & Security Verification:** Confirmed `/health` HTTP `200` on `:5000` and `:5101–:5106`, `/swagger/v1/swagger.json` HTTP `200` on all 6 domain microservices (`:5101–:5106`), six-role JWT authentication through Gateway `:5000`, `401`/`403` RBAC isolation (blocking Doctor from `/api/users`, Nurse from `/api/soap-notes/1/sign` and `/api/prescriptions`, Patient from `/api/patients` and `/api/soap-notes`, FrontDesk from `/api/employees`), internal service isolation (`401` direct without key, `404` via Gateway), and `GET /api/soap-notes/my-summaries` returning only signed visit summaries with zero draft leakage.
- **Live 6-Role Browser Verification:** Verified all 6 user logins (`admin`, `doctor`, `nurse`, `frontdesk`, `billing`, `patient`) in the live React UI against `http://localhost:5000/api` and SQL Server with zero console/HTTP 4xx/5xx errors across `/hrms/*`, `/frontdesk/*`, `/care/*`, and `/portal/*`.

---

## Supporting Documentation & Planned Enhancements

- **Detailed Guides:** [Target Architecture Blueprint](docs/TARGET_MICROSERVICES_ARCHITECTURE.md), [Project Architecture](docs/PROJECT_ARCHITECTURE.md), [Database Design](docs/DATABASE_DESIGN.md), [API Documentation](docs/API_DOCUMENTATION.md), [Setup Guide](docs/SETUP_GUIDE.md), [Database Scripts](Database/README.md).
- **Future Planned Enhancement:** Dedicated Python FastAPI ML Service (`:5107`, Employee Absenteeism Prediction).
