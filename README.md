# CareBridge Healthcare & HRMS Management System

A full-stack **Healthcare & HRMS Management Application** built with **ASP.NET Core Web API (.NET 8)**, a **Hybrid ORM backend (Entity Framework Core + Dapper)**, **Microsoft SQL Server**, and **React (Vite + Tailwind CSS)** following Clean Architecture principles.

---

## Implemented Modules & Role Scope

The platform defines four recognized roles (`Doctor`, `Patient`, `Admin`, `FrontDesk`) in `UserRole` and `dbo.Roles`. Currently, the following modules are implemented and integrated end-to-end with SQL Server:

### 1. Front Desk Module (`FrontDesk` Role)
- **Authentication & Role Protection:** JWT Bearer authentication with BCrypt password hashing (`POST /api/auth/login`, `GET /api/auth/me`).
- **Front Desk Dashboard:** Real-time SQL Server metrics (total patients, today's registrations, pending & total pre-authorizations), 7-day registration chart (Recharts), quick actions, and recent registrations.
- **Manual Patient Registration:** Complete demographic form with client (React Hook Form) and server (`DataAnnotations` + `PatientValidator`) validation, live age calculation from DOB, unique `PAT-YYYY-XXXX` Patient ID generation, and duplicate prevention.
- **AI-Assisted Patient Registration (Groq AI Intake Agent):** Multi-step backend agent (`IAiDocumentExtractorService`) supporting `.png`/`.jpg` (Groq Vision) and `.txt`/`.json`/`.csv`/text `.pdf` (Groq LLM), field normalization, missing-field detection, live SQL Server duplicate check, mandatory Front Desk review/confirmation before saving, and a documented local fallback when no Groq API key is configured.
- **Patient Demographics:** Paginated directory with search by Patient ID, name, or phone number, sorting, profile view, and demographic editing.
- **Pre-Authorization:** Initiate insurance pre-authorization requests for existing patients, attach optional supporting documents (stored safely outside web root), generate unique `PA-YYYY-XXXX` request numbers with `Pending` initial status, and view/download submitted requests.

### 2. HRMS Module — Complete (Phases 1 to 7, `Admin` Role, Powered by Dapper ORM)
- **Dapper ORM Data Access (`IDbConnectionFactory`, `SqlConnectionFactory`, `DapperTypeHandlers`, `HrmsDbSeeder`):** All 6 HRMS repositories (`EmployeeRepository`, `AttendanceRepository`, `LeaveRequestRepository`, `SalarySetupRepository`, `PayrollRepository`, `HrmsDashboardRepository`) and HRMS startup seeding execute parameterized T-SQL queries with `Dapper 2.1.100` against `HealthcareManagementDb`, handling `DateOnly`/`TimeOnly` type mapping, string-stored enums, `OUTPUT INSERTED.Id`, `QueryMultipleAsync`, and explicit `SqlTransaction` rollbacks while Healthcare stays on EF Core.
- **Phase 1 — HRMS Database Foundation:** Added 9 normalized HRMS entities (`Department`, `Employee`, `Holiday`, `AttendanceRecord`, `LeaveRequest`, `SalaryConfiguration`, `SalaryComponent`, `PayrollRun`, `Payslip`) via EF Core Code-First migration (`AddHrmsFoundation`) and matching SQL Server scripts in `Database/Scripts/`. Employees support an optional `UserId` link so staff without login accounts can exist cleanly without duplicating credentials.
- **Phase 2 — Employee Management:** Complete CRUD and status management APIs (`/api/employees`) and React UI (`/hrms/employees`) with search by name or `EmployeeCode`, Department filter, EmploymentStatus filter, duplicate `EmployeeCode`/email/identity prevention, client & backend validation, and Activate/Deactivate toggle.
- **Phase 3 — Attendance Management:** Daily attendance overview with live SQL Server summary cards (`/api/hrms/attendance`, `/hrms/attendance`), search & department/status/date filters, Check-In/Check-Out punch workflow, shift-aware timing & late detection (`Day`: 09:00 AM – 06:00 PM, `Night`: 09:00 PM – 06:00 AM with cross-midnight worked hours calculation), manual mark & regularization (`IsManualOverride`), Monthly Attendance summary with `Holidays` & `WeeklyOff` tracking, and atomic CSV Template/Import/Export.
- **Phase 4 — Leave Requests Management:** Admin-assisted leave application, listing with live status cards and filters (search, Department, LeaveType, Status, date range), request details, and atomic Approve/Reject workflows (`/api/hrms/leaves`, `/hrms/leaves`). Approving a `Pending` request executes inside a SQL Server transaction to mark eligible working days (excluding Sundays and `Holidays`) as `PaidLeave` in Attendance while preserving existing `Present`/manual attendance rows.
- **Phase 5 — Salary Setup Management:** Configurable salary rule templates (`Basic %`, `HRA %`, Special Allowance balance, OT threshold & multiplier, Night Shift allowance), configurable statutory deduction toggles/thresholds (`PF`, `ESI`, `Professional Tax`, `TDS`), custom Earnings/Deductions `SalaryComponents` CRUD + Activate/Deactivate (`/api/hrms/salary-components`), and Employee Salary Structure viewer & gross pay updater (`/api/hrms/employee-salaries`, `/hrms/salary-setup`).
- **Phase 6 — Payroll & Payslips Management:** Transactional monthly payroll generation (`/api/hrms/payroll/generate`, `/hrms/payroll`) using Attendance (`Present`, `HalfDay`, `Absent`, approved `PaidLeave`, OT hours, Night shifts), `SalaryConfiguration`, and `SalaryComponents` with strict `decimal` math; forward-only atomic workflow (`Draft -> Locked -> Approved -> Disbursed`) with `Draft` recalculation; immutable historical `Payslip` snapshots; printable payslip view (`/hrms/payslips/:id`); and zero-dependency A4 `%PDF-1.4` binary export (`/api/hrms/payslips/{id}/download`).
- **Phase 7 — HRMS Dashboard & AI HR Insights Assistant:** Admin landing dashboard (`/hrms/dashboard`, `GET /api/hrms/dashboard/summary`) aggregating live SQL Server KPIs for Employee overview, Today's Attendance & Department-wise breakdown (respecting Holidays and Weekly Offs), Pending Leave Requests, Latest Payroll Run snapshot, dynamic Attention Alerts, and Quick Actions — plus an integrated **Groq AI HR Insights Assistant** (`POST /api/hrms/dashboard/ai-insights`, `HrmsAiAssistantService` + shared `GroqChatClient`) that analyzes live Dapper SQL Server snapshots and answers natural-language Admin questions with structured highlights, recommendations, and automatic local rule fallback.

---

## Technology Stack

| Layer | Technologies |
|---|---|
| **Frontend** | React 19, Vite 8, JavaScript, React Router DOM, Axios, React Hook Form, Tailwind CSS v4, Lucide React, Recharts |
| **Backend** | C#, ASP.NET Core Web API (.NET 8), Entity Framework Core 8 (Healthcare & Migrations), Dapper 2.1.100 (HRMS), JWT Bearer Authentication, BCrypt.Net-Next, Swagger / OpenAPI, Groq REST API (`HttpClient`) |
| **Database** | Microsoft SQL Server (`HealthcareManagementDb` shared cleanly by EF Core and Dapper) |

---

## Folder Structure

```text
Healthcare Management/
├── backend/
│   ├── HealthcareManagement.sln
│   ├── HealthcareManagement.Domain/          # Entities, Enums, BaseEntity
│   ├── HealthcareManagement.Application/     # DTOs, Interfaces, Services, Validators, Exceptions
│   ├── HealthcareManagement.Infrastructure/  # EF Core (ApplicationDbContext, Migrations, Healthcare Repos, DbSeeder) + Dapper (SqlConnectionFactory, DapperTypeHandlers, HrmsDbSeeder, 6 HRMS Repos) + Auth/Storage/AI/PDF services
│   └── HealthcareManagement.API/             # Thin Controllers, Middleware, Extensions, Program.cs, appsettings.json
├── frontend/
│   ├── src/
│   │   ├── components/                       # common/, forms/, hrms/, layout/
│   │   ├── context/                          # AuthContext, ToastContext
│   │   ├── hooks/                            # useToast, useDebounce
│   │   ├── layouts/                          # FrontDeskLayout, HRMSLayout
│   │   ├── pages/                            # auth/Login.jsx, frontdesk/*, hrms/*
│   │   ├── routes/                           # AppRoutes.jsx
│   │   ├── services/                         # api.js, authService.js, dashboardService.js, patientService.js, preAuthorizationService.js, employeeService.js, attendanceService.js, leaveService.js, salaryService.js, payrollService.js
│   │   └── utils/                            # dateUtils.js, validationRules.js
│   ├── .env
│   └── package.json
├── Database/
│   ├── Scripts/                              # 01_HRMS_Tables.sql, 02_HRMS_Indexes.sql
│   └── README.md
├── docs/
│   ├── PROJECT_ARCHITECTURE.md
│   ├── DATABASE_DESIGN.md
│   ├── API_DOCUMENTATION.md
│   ├── SETUP_GUIDE.md
│   └── samples/synthetic-patient-intake-form.png
├── .gitignore
└── README.md
```

---

## Quick Start

### 1. Database & Backend Setup
From `backend/`:
```powershell
dotnet restore HealthcareManagement.sln
dotnet ef database update --project HealthcareManagement.Infrastructure --startup-project HealthcareManagement.API
cd HealthcareManagement.API
dotnet run --launch-profile https
```
*(Or open `backend/HealthcareManagement.sln` in Visual Studio, set `HealthcareManagement.API` as Startup Project, and run the `https` profile.)*

- **HTTP API:** `http://localhost:5122`
- **HTTPS API & Swagger UI:** `https://localhost:7202/swagger`

#### Optional: Enable Live Groq AI Agent
Never hardcode API keys in source files. Configure your Groq API key (`https://console.groq.com`) using Visual Studio **Manage User Secrets** on `HealthcareManagement.API` (or set the `GROQ_API_KEY` environment variable):
```json
{
  "AiServiceSettings": {
    "ApiKey": "gsk_your_groq_api_key"
  }
}
```

### 2. Frontend Setup
From `frontend/`:
```powershell
npm install
npm run dev
```
- **React App URL:** `http://localhost:5173`

---

## Development Login Credentials

`DbSeeder` (EF Core) and `HrmsDbSeeder` (Dapper) automatically create the recognized roles, default hospital departments, default salary configuration, and development accounts on startup (credentials are never stored in React):

| Role | Username | Email | Password | Portal Route |
|---|---|---|---|---|
| **FrontDesk** | `frontdesk` | `frontdesk@healthcare.local` | `FrontDesk@123` | `/frontdesk/dashboard` |
| **Admin (HRMS)** | `admin` | `admin@healthcare.local` | `Admin@123` | `/hrms/dashboard` |

*(Replace `JwtSettings:SecretKey` in `appsettings.json` via User Secrets or environment variables before any non-local deployment.)*

---

## Documentation

- [Project Architecture & Module Guide](docs/PROJECT_ARCHITECTURE.md)
- [Database Design & ER Diagram](docs/DATABASE_DESIGN.md)
- [API Documentation](docs/API_DOCUMENTATION.md)
- [Setup & Testing Guide](docs/SETUP_GUIDE.md)
- [Database SQL Scripts Guide](Database/README.md)

---

## Current Scope & Limitations

- `Doctor` and `Patient` role modules are not yet implemented (defined in `UserRole` and `dbo.Roles` for future phases).
- Within HRMS, **all 7 phases** (`Database Foundation`, `Employee Management`, `Attendance Management`, `Leave Requests Management`, `Salary Setup Management`, `Payroll & Payslips Management`, and `HRMS Dashboard`) are implemented and integrated with SQL Server (using Admin-assisted leave submission since employee self-service login is not part of the current scope).
- Pre-Authorization requests start in `Pending` status without external insurance clearinghouse integration.
