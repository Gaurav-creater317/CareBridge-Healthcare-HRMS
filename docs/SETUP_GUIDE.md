# Setup & Testing Guide

## 1. Prerequisites

- **.NET 8 SDK** (8.0+)
- **Node.js** (18+ or 20+) & **npm**
- **Microsoft SQL Server** (Default instance `localhost`, `.\SQLEXPRESS`, or `(localdb)\MSSQLLocalDB`)
- **EF Core CLI tool** (`dotnet tool install --global dotnet-ef` if not already installed)

---

## 2. Environment & Configuration

### Backend (`backend/HealthcareManagement.API/appsettings.json`)
- `ConnectionStrings:DefaultConnection` defaults to:
  ```text
  Server=localhost;Database=HealthcareManagementDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
  ```
  If using SQL Express or LocalDB, update `Server=localhost` to `Server=.\SQLEXPRESS` or `Server=(localdb)\MSSQLLocalDB`.
- `JwtSettings:SecretKey`: Contains a development-only key. Override via `JwtSettings__SecretKey` environment variable or `dotnet user-secrets` outside development.
- `AiServiceSettings:ApiKey`: Leave empty in development to use the local text parser / synthetic OCR fallback.

### Frontend (`frontend/.env`)
Create or verify `frontend/.env`:
```env
VITE_API_BASE_URL=http://localhost:5122/api
```

---

## 3. Database Migration & Seeding

From the `backend/` folder:
```bash
dotnet restore HealthcareManagement.sln
dotnet build HealthcareManagement.sln
dotnet ef database update --project HealthcareManagement.Infrastructure --startup-project HealthcareManagement.API
```

When `HealthcareManagement.API` starts, `Program.cs` runs `MigrateAsync()`, **EF Core** `DbSeeder.SeedAsync()` (Healthcare/Core data), and **Dapper** `HrmsDbSeeder.SeedAsync()` (HRMS baseline data):
- Seeds the 4 roles (`Doctor`, `Patient`, `Admin`, `FrontDesk`) via EF Core
- Seeds the development Front Desk user (`frontdesk` / `FrontDesk@123`) and HRMS Admin user (`admin` / `Admin@123`) via EF Core
- Seeds 3 synthetic sample patients if the `Patients` table is empty via EF Core
- Seeds 7 default hospital departments (`Medical`, `Nursing`, `Pharmacy`, `Laboratory`, `Radiology`, `Admin`, `Support`) and a default `SalaryConfiguration` via Dapper (`HrmsDbSeeder`)

---

## 4. Running the Application

### Terminal 1 — Backend API
```bash
cd backend/HealthcareManagement.API
dotnet run --launch-profile http
```
- API runs at `http://localhost:5122`
- Swagger UI is available at `http://localhost:5122/swagger`

### Terminal 2 — Frontend React App
```bash
cd frontend
npm install
npm run dev
```
- React app runs at `http://localhost:5173`

---

## 5. Development Login Credentials

- **Front Desk Role:** Username `frontdesk` (or `frontdesk@healthcare.local`) | Password `FrontDesk@123` -> `/frontdesk/dashboard`
- **Admin Role (HRMS):** Username `admin` (or `admin@healthcare.local`) | Password `Admin@123` -> `/hrms/dashboard`

---

## 6. Verification Checklist

### Front Desk Module (`frontdesk`)
1. **Unauthorized Access:** Open `http://localhost:5173/frontdesk/dashboard` while logged out -> redirects to `/login`. Calling `GET http://localhost:5122/api/dashboard/frontdesk` without a JWT returns `401 Unauthorized`.
2. **Front Desk Login:** Sign in with `frontdesk` / `FrontDesk@123` -> navigates to `/frontdesk/dashboard`.
3. **Dashboard Statistics:** Confirm counts and recent registrations match SQL Server data.
4. **Manual Patient Registration:** Submit `/frontdesk/register` -> verifies validation, assigns `PAT-YYYY-XXXX`, persists in SQL Server, and blocks duplicate email/identity with `409 Conflict`.
5. **AI-Assisted Registration:** Open `/frontdesk/ai-register`, click **Download Synthetic Sample (.txt)** (or upload a form `.png`/`.jpg` when Groq AI key is configured), click **Extract Patient Details**, review/edit the populated form, and click **Confirm & Register Patient**.
6. **Patient Demographics:** Search by Patient ID, name, or phone number on `/frontdesk/patients`; test sorting and pagination; open Patient Details and Edit Demographics.
7. **Pre-Authorization:** Open `/frontdesk/preauthorization`, select an existing patient, fill insurance/procedure/cost details, optionally attach a document, submit (`PA-YYYY-XXXX`, status `Pending`), and inspect/download from the submitted requests table.

### HRMS Module (`admin` — Phases 1 to 7)
8. **Role Isolation:** Log in as `frontdesk` and attempt `http://localhost:5173/hrms/dashboard` -> blocked/redirected; API returns `403 Forbidden`.
9. **HRMS Dashboard (`/hrms/dashboard`):** Confirm `admin` login redirects to `/hrms/dashboard` with live Employee, Today's Attendance, Department breakdown, Pending Leave, Latest Payroll, Attention Alerts, and **Refresh Data** button.
10. **Employee Management (`/hrms/employees`):** Create an employee (with `Day` or `Night` shift), test duplicate `EmployeeCode` rejection (`409 Conflict`), search/filter by department/status, edit details, and Activate/Deactivate.
11. **Attendance Management (`/hrms/attendance`):** Record Check-In & Check-Out (Day `09:00 AM–06:00 PM` / Night `09:00 PM–06:00 AM`), test manual Mark/Edit (`IsManualOverride`), inspect **Monthly Attendance View**, and test **CSV Template / Import / Export**.
12. **Leave Requests Management (`/hrms/leaves`):** Submit an Admin-assisted leave request, test overlap & Sunday-only rejection, reject a request (verify Attendance stays unchanged), and approve a request (verify unmarked working days become `PaidLeave` while existing `Present` records are preserved).
13. **Salary Setup Management (`/hrms/salary-setup`):** Edit Salary Configuration percentages and statutory toggles, add/edit/deactivate Earning and Deduction components in Salary Components, and update an employee's Monthly Gross Salary in Employee Salary Structure.
14. **Payroll & Payslips (`/hrms/payroll`):** Generate `December 2026` payroll (`Draft`), verify duplicate rejection (`409 Conflict`), step through `Recalculate -> Lock -> Approve -> Disbursed`, verify historical payslip immutability after changing employee gross salary, inspect `/hrms/payslips/:id`, print cleanly, and download `.pdf`.
