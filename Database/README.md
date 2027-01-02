# Healthcare Management - HRMS Database Scripts

This folder contains SQL Server DDL scripts for the **HRMS (Human Resource Management System)** database foundation, matching the Entity Framework Core migration (`AddHrmsFoundation`).

---

## Folder Contents

- `Scripts/01_HRMS_Tables.sql` — Creates the 9 new HRMS tables (`Departments`, `Employees`, `Holidays`, `AttendanceRecords`, `LeaveRequests`, `SalaryConfigurations`, `SalaryComponents`, `PayrollRuns`, `Payslips`) with primary keys, foreign keys, data types, decimal precision, and check/default constraints.
- `Scripts/02_HRMS_Indexes.sql` — Creates unique constraints and performance indexes for HRMS queries.

---

## Important Notes

1. **No Duplicate Tables:** Existing Healthcare tables (`Roles`, `Users`, `Patients`, `InsuranceDetails`, `PreAuthorizations`, `PreAuthorizationDocuments`) and microservice schema tables (`auth.*`, `appt.*`, `clinical.*`, `billing.*`) are managed separately by their owning services and are **not** duplicated here. Notice also that the Python ML service (`ml-service`) requires no additional database tables — it reads synthetic training data from CSV while `CareBridge.HrmsService` queries `dbo.Employees` and `dbo.AttendanceRecords` read-only via Dapper.
2. **Prerequisites:** Run these scripts only against a database that already has the existing Healthcare tables (`Roles`, `Users`, etc.) created by `InitialCreate`.
3. **Choose One Deployment Method (Do Not Mix Both on the Same Database Without Tracking):**
   - **Recommended (EF Core Code-First):** Run `dotnet ef database update` from `backend/` so `__EFMigrationsHistory` tracks `AddHrmsFoundation`.
   - **Manual SQL Deployment (DBA / Review):** Execute `01_HRMS_Tables.sql` followed by `02_HRMS_Indexes.sql` in SQL Server Management Studio (SSMS) or `sqlcmd`. Both scripts are idempotent (`IF OBJECT_ID(...) IS NULL` / `IF NOT EXISTS (...)`).

---

## Execution Instructions

### Option A: Using SQL Server Management Studio (SSMS)
1. Connect to your SQL Server instance and select the `HealthcareManagementDb` database.
2. Open `Database/Scripts/01_HRMS_Tables.sql` and click **Execute**.
3. Open `Database/Scripts/02_HRMS_Indexes.sql` and click **Execute**.

### Option B: Using `sqlcmd` (Command Line)
Run from the repository root:

```powershell
sqlcmd -S localhost -E -C -d HealthcareManagementDb -i "Database\Scripts\01_HRMS_Tables.sql"
sqlcmd -S localhost -E -C -d HealthcareManagementDb -i "Database\Scripts\02_HRMS_Indexes.sql"
```

Replace `-S localhost -E` with your SQL Server instance and credentials (e.g., `-S .\SQLEXPRESS -E` or `-U <user> -P <password>`) if needed.
