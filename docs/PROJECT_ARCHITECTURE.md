# Project Architecture & Module Guide

## 1. Architectural Overview

The backend follows a clean, four-project layered architecture designed to be straightforward for a trainee developer to read, maintain, and explain:

1. **HealthcareManagement.Domain** — Contains only core C# entities (`Role`, `User`, `Patient`, `InsuranceDetail`, `PreAuthorization`, `PreAuthorizationDocument`, plus HRMS entities `Department`, `Employee`, `Holiday`, `AttendanceRecord`, `LeaveRequest`, `SalaryConfiguration`, `SalaryComponent`, `PayrollRun`, `Payslip`), enums (`UserRole`, `Gender`, `PreAuthorizationStatus`, `EmployeeShift`, `EmploymentStatus`, `AttendanceStatus`, `LeaveType`, `LeaveStatus`, `SalaryComponentType`, `SalaryCalculationMode`, `PayrollStatus`), and `BaseEntity`. It has **zero** external package dependencies.
2. **HealthcareManagement.Application** — Contains DTOs, custom exception types (`NotFoundException`, `ConflictException`, `ValidationException`, `UnauthorizedException`), validator helpers (`PatientValidator`, `PreAuthorizationValidator`, `EmployeeValidator`, `AttendanceValidator`, `LeaveRequestValidator`), repository/service interfaces, and business service implementations (`AuthService`, `DashboardService`, `PatientService`, `PreAuthorizationService`, `EmployeeService`, `AttendanceService`, `LeaveRequestService`).
3. **HealthcareManagement.Infrastructure** — Implements a **Hybrid ORM** data-access layer sharing the same SQL Server database (`HealthcareManagementDb`):
   - **Entity Framework Core 8 (`ApplicationDbContext`, Fluent API `Configurations/`, `Migrations/`, `DbSeeder`)**: Manages database schema migrations and powers the Healthcare module (`UserRepository`, `PatientRepository`, `PreAuthorizationRepository`).
   - **Dapper ORM 2.1 (`IDbConnectionFactory`, `SqlConnectionFactory`, `DapperTypeHandlers`, `HrmsDbSeeder`)**: Powers all 6 HRMS repositories (`EmployeeRepository`, `AttendanceRepository`, `LeaveRequestRepository`, `SalarySetupRepository`, `PayrollRepository`, `HrmsDashboardRepository`) using parameterized T-SQL, `QueryMultipleAsync`, explicit `SqlTransaction` blocks, and custom `DateOnly`/`TimeOnly` handlers, alongside external services (`JwtTokenGenerator`, `PasswordHasherService`, `LocalFileStorageService`, `AiDocumentExtractorService`, `PayslipPdfGeneratorService`).
4. **HealthcareManagement.API** — Thin ASP.NET Core controllers, centralized `ExceptionHandlingMiddleware`, dependency injection & JWT setup in `Extensions/`, `Program.cs`, and `appsettings.json`.

### Key Design Decisions
- **No unnecessary abstractions**: Instead of MediatR, CQRS, AutoMapper, or generic repositories, each domain area has explicit, readable services and repositories.
- **Role Extensibility**: `UserRole` enum and the `Roles` table define `Doctor`, `Patient`, `Admin`, and `FrontDesk`. Front Desk controllers enforce `[Authorize(Roles = "FrontDesk")]`, and HRMS controllers enforce `[Authorize(Roles = "Admin")]`. Future `Doctor` and `Patient` modules can add their own controllers and `[Authorize(Roles = "...")]` attributes without altering existing code.
- **Hybrid ORM via Clean Architecture**: Because `HealthcareManagement.Application` depends strictly on repository interfaces (`IEmployeeRepository`, `IPayrollRepository`, etc.) rather than a specific ORM, migrating HRMS runtime queries and seeding from EF Core to Dapper required changes **only inside `Infrastructure` and DI setup**, leaving all API controllers, Application validators/calculators/services, and React pages untouched.
- **Centralized Error Handling**: `ExceptionHandlingMiddleware` catches `AppException` subclasses and unhandled errors, returning consistent `{ statusCode, message, errors }` JSON responses without logging sensitive patient payloads.

---

## 2. End-to-End Module Breakdown

### Module 1: Authentication & Role Guard
1. **What it does**: Authenticates Front Desk users via username/email + password, issues a signed JWT token containing the user's role claim, and protects Front Desk API endpoints and React routes.
2. **Why its files exist**:
   - Backend: `AuthController.cs` (HTTP endpoints), `AuthService.cs` (credential verification), `UserRepository.cs` (database lookup), `PasswordHasherService.cs` (BCrypt verify), `JwtTokenGenerator.cs` (JWT creation).
   - Frontend: `authService.js` (HTTP calls), `AuthContext.jsx` (session state & `/auth/me` verification), `Login.jsx` (login form), `AppRoutes.jsx` (`ProtectedFrontDeskRoute`).
3. **How React communicates with .NET**: `Login.jsx` submits credentials via `POST /api/auth/login`. Axios (`api.js`) stores the returned JWT in `localStorage` and attaches `Authorization: Bearer <token>` on every subsequent request.
4. **How .NET communicates with SQL Server**: `UserRepository` queries `Users` joined (`Include`) with `Roles` via `ApplicationDbContext`.
5. **How business logic works**: `AuthService.LoginAsync` normalizes the username/email, verifies `IsActive`, validates the password against `PasswordHash` using BCrypt, and returns the token + user DTO. All Front Desk API controllers enforce `[Authorize(Roles = "FrontDesk")]`.
6. **How to test it**: Attempt `GET /api/dashboard/frontdesk` without a token (`401 Unauthorized`), log in on `/login` with invalid credentials (error banner), then log in with valid Front Desk credentials (`200 OK` + redirect to `/frontdesk/dashboard`).

---

### Module 2: Front Desk Dashboard
1. **What it does**: Displays live clinic metrics (total registered patients, today's registrations, pending pre-authorizations, total pre-authorizations), a 7-day registration bar chart, quick action links, and the 5 most recent patient registrations.
2. **Why its files exist**:
   - Backend: `DashboardController.cs`, `DashboardService.cs`, `FrontDeskDashboardDto.cs`.
   - Frontend: `dashboardService.js`, `Dashboard.jsx`, `StatCard.jsx`.
3. **How React communicates with .NET**: `Dashboard.jsx` calls `GET /api/dashboard/frontdesk` on mount via `dashboardService.getFrontDeskStats()`.
4. **How .NET communicates with SQL Server**: `DashboardService` calls aggregate query methods on `IPatientRepository` and `IPreAuthorizationRepository` (`CountAsync`, date-filtered counts, `Take(5)` ordered by `CreatedAt DESC`).
5. **How business logic works**: Computes UTC date ranges for today and the last 7 days, fills missing days in the 7-day series with `0`, and computes each recent patient's age via `Patient.CalculateAge()`.
6. **How to test it**: Register a new patient and return to `/frontdesk/dashboard`; verify **Total Registered Patients**, **Today's Registrations**, and **Recent Patient Registrations** update immediately from SQL Server.

---

### Module 3A: Manual Patient Registration
1. **What it does**: Captures patient demographics, validates all inputs on both client and server, prevents duplicate registrations, generates a unique `PAT-YYYY-XXXX` Patient ID, and persists the patient in SQL Server.
2. **Why its files exist**:
   - Backend: `PatientsController.cs` (`POST /api/patients`), `PatientService.cs`, `PatientValidator.cs`, `CreatePatientDto.cs`, `PatientRepository.cs`.
   - Frontend: `PatientRegistration.jsx`, `PatientForm.jsx` (shared form component), `validationRules.js`, `dateUtils.js`.
3. **How React communicates with .NET**: `PatientForm` validates inputs via React Hook Form, calculates age live from DOB, and submits JSON to `POST /api/patients`.
4. **How .NET communicates with SQL Server**: `PatientRepository.FindDuplicateAsync` checks for matching email or exact identity (`FirstName` + `LastName` + `DateOfBirth` + `PhoneNumber`), `GenerateNextPatientCodeAsync` finds the latest sequential code for the year, and `AddAsync` inserts into `Patients`.
5. **How business logic works**: `PatientValidator` ensures DOB is not in the future or > 150 years old, phone numbers contain 7–15 digits, and blood group (if provided) is valid. Duplicates throw `ConflictException` (`409 Conflict`).
6. **How to test it**: Submit an empty form (inline field errors), submit a valid patient (`201 Created` + redirect to profile), then submit the same email again (`409 Conflict` toast error).

---

### Module 3B: AI-Powered Patient Registration
1. **What it does**: Accepts an uploaded patient document, extracts structured fields via `IAiDocumentExtractorService`, populates `PatientForm` for review and editing, and saves only after the Front Desk employee manually confirms.
2. **Why its files exist**:
   - Backend: `AiRegistrationController.cs`, `IAiDocumentExtractorService.cs`, `AiDocumentExtractorService.cs`, `AiExtractResponseDto.cs`.
   - Frontend: `AIRegistration.jsx`, `patientService.js` (`extractFromDocument`), `PatientForm.jsx`.
3. **How React communicates with .NET**: `AIRegistration.jsx` uploads the file as `multipart/form-data` to `POST /api/ai-registration/extract`. Upon review, submitting the form sends confirmed JSON to `POST /api/patients`.
4. **How .NET communicates with SQL Server**: Extraction itself does not write to SQL Server; persistence happens only when the employee confirms and submits to `POST /api/patients`.
5. **How business logic works**: `AiDocumentExtractorService` checks file extension (`.txt`, `.json`, `.csv`, `.pdf`, `.png`, `.jpg`, `.jpeg`) and size (max 5 MB). If `AiServiceSettings:ApiKey` is empty, `.txt`/`.csv`/`.json` files are parsed locally with key-value/JSON extraction, while image/PDF files return a clearly labeled synthetic demo fallback (`IsFallbackMode = true`).
6. **How to test it**: Click **Download Synthetic Sample (.txt)** on `/frontdesk/ai-register`, upload the file, click **Extract Patient Details**, edit a field in the populated form, and click **Confirm & Register Patient**.

---

### Module 4: Patient Demographics
1. **What it does**: Lists registered patients with pagination, sorting, and search (by Patient ID, name, or phone number), displays full individual profiles, and allows editing demographic information.
2. **Why its files exist**:
   - Backend: `PatientsController.cs` (`GET /api/patients`, `GET /api/patients/search`, `GET /api/patients/{id}`, `PUT /api/patients/{id}`), `PatientService.cs`, `PatientRepository.cs`.
   - Frontend: `PatientList.jsx`, `PatientDetails.jsx`, `EditPatient.jsx`, `Pagination.jsx`, `useDebounce.js`.
3. **How React communicates with .NET**: `PatientList.jsx` debounces search input and requests `GET /api/patients?page=1&pageSize=10&search=...&sortBy=...&sortDir=...`. `PatientDetails.jsx` fetches `GET /api/patients/{id}`, and `EditPatient.jsx` submits `PUT /api/patients/{id}`.
4. **How .NET communicates with SQL Server**: `PatientRepository.GetPagedAsync` executes server-side filtering (`Where`), dynamic ordering (`OrderBy` / `OrderByDescending`), `CountAsync`, and `Skip`/`Take` pagination in SQL Server.
5. **How business logic works**: `UpdatePatientAsync` re-runs `PatientValidator`, checks for duplicates excluding the current patient ID, updates fields, and `ApplicationDbContext.SaveChangesAsync` refreshes `UpdatedAt`.
6. **How to test it**: Search by `PAT-`, partial name, or phone number; change sort order; open a patient profile; click **Edit Demographics** and save an update.

---

### Module 5: Pre-Authorization
1. **What it does**: Enables Front Desk staff to select an existing patient, record insurance and procedure details with optional supporting documents, generate a unique request number (`PA-YYYY-XXXX`) with `Pending` status, and view/download submitted requests.
2. **Why its files exist**:
   - Backend: `PreAuthorizationsController.cs`, `PreAuthorizationService.cs`, `PreAuthorizationValidator.cs`, `PreAuthorizationRepository.cs`, `LocalFileStorageService.cs`.
   - Frontend: `PreAuthorization.jsx`, `preAuthorizationService.js`, `StatusBadge.jsx`.
3. **How React communicates with .NET**: `PreAuthorization.jsx` sends `multipart/form-data` (form fields + optional files) to `POST /api/preauthorizations`, loads submitted requests from `GET /api/preauthorizations`, and downloads files via authenticated blob fetch (`GET /api/preauthorizations/{id}/documents/{docId}`).
4. **How .NET communicates with SQL Server**: `PreAuthorizationService` verifies the patient exists, reuses or creates an `InsuranceDetail` row for `(PatientId, PolicyNumber)`, inserts `PreAuthorization` with `Status = Pending`, and inserts `PreAuthorizationDocuments` rows storing generated safe filenames while binary files are saved outside web root in `App_Data/uploads`.
5. **How business logic works**: Validates cost > 0, request date within +/- 1 year, and up to 5 supporting files (`.pdf`, `.png`, `.jpg`, `.jpeg`, `.txt`, max 5 MB each).
6. **How to test it**: Select a patient, enter insurance and procedure details, optionally attach a `.pdf` or `.txt` file, submit, verify the `PA-YYYY-XXXX` request appears with `Pending` status, and click **View** -> **Download** to verify protected document retrieval.

---

### Module 6: HRMS Employee Management (`Admin` Role — Phase 2)
1. **What it does**: Enables HRMS Administrators (`/hrms/employees`) to view, search, filter, create, edit, and activate/deactivate hospital staff records across seeded departments while keeping `UserId` optional for employees without login accounts.
2. **Why its files exist**:
   - Backend: `EmployeesController.cs`, `EmployeeService.cs`, `EmployeeValidator.cs`, `EmployeeRepository.cs`, `Employee/*.cs` DTOs.
   - Frontend: `EmployeeList.jsx`, `AddEmployee.jsx`, `EditEmployee.jsx`, `EmployeeDetails.jsx`, `EmployeeForm.jsx`, `employeeService.js`.
3. **How React communicates with .NET**: `EmployeeList.jsx` debounces search and requests `GET /api/employees` with department/status filters and pagination; forms send JSON to `POST /api/employees`, `PUT /api/employees/{id}`, and `PATCH /api/employees/{id}/status`.
4. **How .NET communicates with SQL Server**: `EmployeeRepository` uses `IDbConnectionFactory` + **Dapper** to run `QueryMultipleAsync` (`COUNT(1)` + `OFFSET/FETCH` pagination) joined with `Departments`, uniqueness/existence queries, and parameterized `INSERT ... OUTPUT INSERTED.Id` / `UPDATE` commands.
5. **How business logic works**: `EmployeeValidator` validates required fields, valid `DepartmentId`, joining date, shift (`Day`/`Night`), gross salary > 0, and `EmployeeService` prevents duplicate `EmployeeCode`, email, or identity conflicts (`409 Conflict`).
6. **How to test it**: Sign in as `admin`, create an employee under `/hrms/employees/new`, test duplicate `EmployeeCode` rejection (`409`), filter by department/status, edit details, and toggle Activate/Deactivate.

---

### Module 7: HRMS Attendance Management (`Admin` Role — Phase 3)
1. **What it does**: Manages daily staff attendance (`/hrms/attendance`) with real-time overview StatCards, Check-In / Check-Out punches, manual marking and regularization (`IsManualOverride`), Monthly Attendance View with `Holidays` & `WeeklyOff`, and CSV Template / Import / Export.
2. **Why its files exist**:
   - Backend: `AttendanceController.cs`, `AttendanceService.cs`, `AttendanceValidator.cs`, `AttendanceRepository.cs`, `AttendanceDtos.cs`.
   - Frontend: `Attendance.jsx`, `AttendanceFormModal.jsx`, `MonthlyAttendancePanel.jsx`, `attendanceService.js`.
3. **How React communicates with .NET**: `Attendance.jsx` loads daily summary/rows via `GET /api/hrms/attendance`, submits punches/overrides via `check-in`, `check-out`, `POST`, and `PUT`, fetches monthly breakdowns via `monthly-summary`, and streams `.csv` files for import/export.
4. **How .NET communicates with SQL Server**: `AttendanceRepository` uses **Dapper** (with custom `DateOnly` and `TimeOnly` type handlers) to read/write `AttendanceRecords` (enforcing unique `(EmployeeId, Date)`), active `Employees`, and `Holidays`, running CSV bulk inserts (`AddRangeAsync`) inside an explicit `SqlTransaction` so failed batches roll back cleanly.
5. **How business logic works**: `AttendanceValidator` calculates `WorkedHours` and shift-aware `IsLate` cutoffs (`Day` shift `09:00 AM–06:00 PM` with `09:15 AM` cutoff; `Night` shift `09:00 PM–06:00 AM` with `09:15 PM` cutoff and cross-midnight wrap up to 16h), rejects future dates or inactive employees, and validates CSV batches atomically.
6. **How to test it**: Punch Check-In & Check-Out for Day and Night employees, verify `WorkedHours` and `Late` badges, inspect Monthly Attendance View, and upload a CSV from `CSV Template` on an unmarked date.

---

### Module 8: HRMS Leave Requests Management (`Admin` Role — Phase 4)
1. **What it does**: Provides Admin-assisted leave submission (`/hrms/leaves`), search and multi-filter listing, request details modal, and atomic Approve / Reject review workflows synchronized with Attendance Management.
2. **Why its files exist**:
   - Backend: `LeaveRequestsController.cs`, `LeaveRequestService.cs`, `LeaveRequestValidator.cs`, `LeaveRequestRepository.cs`, `LeaveRequestDtos.cs`.
   - Frontend: `LeaveRequests.jsx`, `LeaveApplyModal.jsx`, `LeaveReviewModal.jsx`, `leaveService.js`.
3. **How React communicates with .NET**: `LeaveRequests.jsx` fetches requests and live counts from `GET /api/hrms/leaves`, submits new leaves to `POST /api/hrms/leaves`, and triggers `PUT /api/hrms/leaves/{id}/approve` or `reject` after confirmation.
4. **How .NET communicates with SQL Server**: `LeaveRequestRepository` uses **Dapper** multi-mapping joins (`LeaveRequests` + `Employees` + `Departments` + `Users`) and executes `ApproveWithAttendanceTransactionAsync` inside a `SqlTransaction` (`UPDATE ... WHERE Status = 'Pending'` + `PaidLeave` row insertion).
5. **How business logic works**: `LeaveRequestValidator` computes working leave days excluding Sundays and `Holidays`, prevents overlapping `Pending`/`Approved` requests (`409 Conflict`), ensures only `Pending` requests can transition, and during approval atomically updates `LeaveRequest.Status` while inserting `PaidLeave` attendance rows without overwriting existing `Present` or manual attendance records.
6. **How to test it**: Apply leave spanning an existing `Present` date and a Sunday, verify overlap rejection, reject one request (confirm Attendance stays untouched), and approve another (confirm `PaidLeave` appears only on eligible unmarked working days).

---

### Module 9: HRMS Salary Setup Management (`Admin` Role — Phase 5)
1. **What it does**: Allows HRMS Administrators (`/hrms/salary-setup`) to configure hospital-wide salary percentages (`Basic`, `HRA`, `Special Allowance` balance), Overtime and Night Shift allowances, statutory toggles (`PF`, `ESI`, `Professional Tax`, `TDS`), reusable Earning/Deduction `SalaryComponents`, and per-employee `MonthlyGrossSalary` structures without processing monthly payroll runs.
2. **Why its files exist**:
   - Backend: `SalaryConfigurationController.cs`, `SalaryComponentsController.cs`, `EmployeeSalariesController.cs`, `SalarySetupService.cs`, `SalarySetupValidator.cs`, `SalarySetupRepository.cs`, `SalarySetupDtos.cs`.
   - Frontend: `SalarySetup.jsx`, `SalaryConfigurationPanel.jsx`, `SalaryComponentModal.jsx`, `EmployeeSalaryModal.jsx`, `salaryService.js`.
3. **How React communicates with .NET**: `SalarySetup.jsx` loads active configuration, components, and employee salary structures on mount via `/api/hrms/salary-configuration`, `/api/hrms/salary-components`, and `/api/hrms/employee-salaries`, and dispatches `PUT`, `POST`, and `PATCH` requests with confirmation dialogs.
4. **How .NET communicates with SQL Server**: `SalarySetupRepository` uses **Dapper** to read/insert/update `SalaryConfigurations`, `SalaryComponents`, and `Employees` (`MonthlyGrossSalary`), while `HrmsDbSeeder` seeds a default `SalaryConfiguration` row at startup via Dapper.
5. **How business logic works**: `SalarySetupValidator` enforces `BasicPercent + HraPercent <= 100`, valid OT bounds (`1–24` hrs, `1–10x`), non-negative statutory thresholds, and component `PercentOfGross <= 100%`; `SalarySetupService` prevents duplicate component names (`409 Conflict`) and dynamically projects Basic / HRA / Special Allowance amounts per employee without altering historical `Payslip` records.
6. **How to test it**: Edit `Basic %` / `HRA %` and toggle PF in **Salary Configuration**, add/edit/deactivate custom components in **Salary Components**, and update an employee's Monthly Gross in **Employee Salary Structure**.

---

### Module 10: HRMS Payroll & Payslips Management (`Admin` Role — Phase 6)
1. **What it does**: Enables HRMS Administrators (`/hrms/payroll`, `/hrms/payroll/:id`, `/hrms/payslips/:id`) to generate monthly `PayrollRun` records from SQL Server Attendance, approved Leaves, and Salary Setup rules, transition payrolls through `Draft -> Locked -> Approved -> Disbursed`, review employee payslips, print clean slips, and download PDF files.
2. **Why its files exist**:
   - Backend: `PayrollController.cs`, `PayslipsController.cs`, `PayrollService.cs`, `PayrollCalculator.cs`, `PayrollRepository.cs`, `PayslipPdfGeneratorService.cs`, `PayrollDtos.cs`.
   - Frontend: `Payroll.jsx`, `PayrollDetails.jsx`, `PayslipDetails.jsx`, `payrollService.js`.
3. **How React communicates with .NET**: `Payroll.jsx` posts `{ year, month }` to `POST /api/hrms/payroll/generate`, `PayrollDetails.jsx` calls `recalculate`, `lock`, `approve`, and `disburse` endpoints with confirmation dialogs, and `PayslipDetails.jsx` fetches immutable payslip snapshots and streams `application/pdf` blobs from `/api/hrms/payslips/{id}/download`.
4. **How .NET communicates with SQL Server**: `PayrollRepository` uses **Dapper** (`QueryMultipleAsync` + `SqlTransaction`) to persist `PayrollRuns` and `Payslips` atomically, enforce duplicate period protection via the unique index on `PayrollMonth`, replace `Draft` payslips conditionally (`WHERE Status = 'Draft'`), and guard workflow transitions with conditional `UPDATE` row-count checks.
5. **How business logic works**: `PayrollCalculator` uses `decimal` financial math to compute LOP (`Absent + 0.5 * HalfDay`), pro-rated earnings, OT, Night Shift allowance, active custom components, and configured statutory deductions (`PF`, `ESI`, `PT`, `TDS`), saving immutable snapshot columns in `dbo.Payslips`.
6. **How to test it**: Generate payroll for `December 2026`, test duplicate rejection (`409`), step through `Draft -> Recalculate -> Lock -> Approve -> Disburse`, update an employee's gross salary to confirm historical payslips stay unchanged, and download/print a PDF payslip.

---

### Module 11: HRMS Dashboard & AI HR Insights Assistant (`Admin` Role — Phase 7)
1. **What it does**: Serves as the Admin landing overview (`/hrms/dashboard`), combining live Employee counts, Today's Attendance & Department breakdown, Pending Leave Requests, Latest Payroll summary, dynamic Attention Alerts, Quick Actions, and an interactive **AI HR Insights Assistant** powered by **Groq LLM + Dapper SQL Server data**.
2. **Why its files exist**:
   - Backend: `HrmsDashboardController.cs`, `HrmsDashboardService.cs`, `HrmsAiAssistantService.cs`, `GroqChatClient.cs`, `HrmsDashboardRepository.cs`, `IHrmsDashboardService.cs`, `IHrmsAiAssistantService.cs`, `IHrmsDashboardRepository.cs`, `HrmsDashboardDtos.cs`.
   - Frontend: `HRMSDashboard.jsx`, `dashboardService.js` (`getHrmsSummary`, `getHrmsAiInsights`), plus landing redirects in `Login.jsx` and `AppRoutes.jsx`.
3. **How React communicates with .NET**: `HRMSDashboard.jsx` calls `GET /api/hrms/dashboard/summary` on mount and manual refresh, and calls `POST /api/hrms/dashboard/ai-insights` when the Admin clicks **Generate AI Insights**, quick-prompt chips, or **Ask AI**.
4. **How .NET communicates with SQL Server & Groq AI**: `HrmsDashboardRepository` executes 7 fast, read-only **Dapper** queries via `IDbConnectionFactory`; `HrmsAiAssistantService` converts those aggregated SQL Server metrics into a non-PII JSON snapshot and invokes Groq via shared `GroqChatClient` (falling back safely to deterministic local rules if no Groq key is configured).
5. **How business logic works**: `HrmsDashboardService` aggregates counts per status and department without double-counting, excludes `Pending`/`Rejected` leave requests from `OnLeave`, fetches the latest `PayrollRun` by `PayrollMonth` + `CreatedAt`, and raises Attention Alerts dynamically (suppressing missing-attendance alerts on Sundays and Holidays).
6. **How to test it**: Sign in as `admin` (lands on `/hrms/dashboard`), click **Generate AI Insights** or ask `"Which departments need attendance attention today?"`, verify live `Groq AI Agent (<model>)` highlights match SQL Server numbers, and confirm `frontdesk` users remain restricted to `/frontdesk/dashboard`.

---

## 3. Dapper ORM Integration & Key Concepts (HRMS)

1. **Connection Lifecycle (`IDbConnectionFactory` / `SqlConnectionFactory`)**: Registered in `ServiceCollectionExtensions.cs`; creates short-lived pooled `SqlConnection` instances per repository call (`await using`) using `ConnectionStrings:DefaultConnection` rather than holding a shared open singleton connection.
2. **Type Handlers (`DapperTypeHandlers.cs`)**: Registers `SqlMapper.TypeHandler<DateOnly>` (`DbType.Date`) and `SqlMapper.TypeHandler<TimeOnly>` (`DbType.Time`) on startup so .NET `DateOnly`/`TimeOnly` (and nullable variants) serialize cleanly with `Microsoft.Data.SqlClient`.
3. **String Enums & Explicit Audit Fields**: Because EF Core Fluent API uses `HasConversion<string>()`, Dapper write/filter parameters pass `.ToString()` (e.g., `'Active'`, `'Present'`, `'Draft'`) so enum values stay readable strings in SQL Server, and `INSERT`/`UPDATE` SQL sets `CreatedAt`/`UpdatedAt` (`DateTime.UtcNow`) plus `OUTPUT INSERTED.Id`.
4. **Transactions & SQL Injection Safety**: Multi-step workflows (`AddRangeAsync` CSV import, `ApproveWithAttendanceTransactionAsync`, `CreatePayrollRunWithPayslipsAsync`, `ReplaceDraftPayslipsAsync`, `HrmsDbSeeder`) wrap all commands in `SqlTransaction` with automatic rollback on exceptions or concurrent status conflicts, and every query uses `@Parameters`.
