# Database Design

The database (`HealthcareManagementDb`) schema is managed using **Entity Framework Core Code First** targeting **Microsoft SQL Server**. At runtime, **Healthcare repositories** read/write through `ApplicationDbContext` (where `SaveChangesAsync` populates `Id`, `CreatedAt`, `UpdatedAt`), while **HRMS repositories and `HrmsDbSeeder`** execute parameterized **Dapper** T-SQL queries that explicitly pass `CreatedAt`/`UpdatedAt` and use `OUTPUT INSERTED.Id` while honoring all EF-defined constraints and string-enum columns.

---

## 1. Entity-Relationship Diagram

```mermaid
erDiagram
    Roles ||--o{ Users : "has many"
    Patients ||--o{ InsuranceDetails : "holds"
    Patients ||--o{ PreAuthorizations : "requests"
    InsuranceDetails ||--o{ PreAuthorizations : "covers"
    PreAuthorizations ||--o{ PreAuthorizationDocuments : "attaches"

    Departments ||--o{ Employees : "contains"
    Users |o--o| Employees : "optional login"
    Employees ||--o{ AttendanceRecords : "logs"
    Employees ||--o{ LeaveRequests : "applies"
    Users ||--o{ LeaveRequests : "reviews"
    SalaryConfigurations ||--o{ SalaryComponents : "defines"
    Users ||--o{ PayrollRuns : "processes"
    PayrollRuns ||--o{ Payslips : "generates"
    Employees ||--o{ Payslips : "receives"

    Roles {
        int Id PK
        nvarchar(50) Name UK
        nvarchar(250) Description
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Users {
        int Id PK
        nvarchar(150) FullName
        nvarchar(100) Username UK
        nvarchar(150) Email UK
        nvarchar(255) PasswordHash
        bit IsActive
        int RoleId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Patients {
        int Id PK
        nvarchar(30) PatientCode UK
        nvarchar(100) FirstName
        nvarchar(100) LastName
        date DateOfBirth
        nvarchar(20) Gender
        nvarchar(20) PhoneNumber
        nvarchar(150) Email IX
        nvarchar(250) Address
        nvarchar(100) City
        nvarchar(100) State
        nvarchar(20) PostalCode
        nvarchar(10) BloodGroup
        nvarchar(150) EmergencyContactName
        nvarchar(20) EmergencyContactNumber
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    InsuranceDetails {
        int Id PK
        int PatientId FK
        nvarchar(150) InsuranceProvider
        nvarchar(100) PolicyNumber
        nvarchar(150) PolicyHolderName
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    PreAuthorizations {
        int Id PK
        nvarchar(30) RequestNumber UK
        int PatientId FK
        int InsuranceDetailId FK
        nvarchar(250) RequestedProcedure
        nvarchar(1000) ReasonForRequest
        decimal(18_2) EstimatedCost
        date RequestDate
        nvarchar(30) Status
        nvarchar(1000) AdditionalNotes
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    PreAuthorizationDocuments {
        int Id PK
        int PreAuthorizationId FK
        nvarchar(255) OriginalFileName
        nvarchar(255) StoredFileName
        nvarchar(100) ContentType
        bigint FileSizeBytes
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Departments {
        int Id PK
        nvarchar(100) Name UK
        nvarchar(250) Description
        bit IsActive
    }

    Employees {
        int Id PK
        nvarchar(30) EmployeeCode UK
        nvarchar(100) FirstName
        nvarchar(100) LastName
        nvarchar(150) Email UK_Nullable
        int DepartmentId FK
        int UserId FK_Nullable
        nvarchar(20) Shift
        nvarchar(30) EmploymentStatus
        decimal(18_2) MonthlyGrossSalary
    }

    Holidays {
        int Id PK
        date Date UK
        nvarchar(150) Name
    }

    AttendanceRecords {
        int Id PK
        int EmployeeId FK
        date Date
        nvarchar(20) Status
        time CheckInTime
        time CheckOutTime
        decimal(5_2) WorkedHours
        bit IsLate
        bit IsManualOverride
    }

    LeaveRequests {
        int Id PK
        int EmployeeId FK
        nvarchar(20) LeaveType
        date FromDate
        date ToDate
        nvarchar(500) Reason
        nvarchar(20) Status
        int ReviewedByUserId FK_Nullable
        datetime2 ReviewedAt
        nvarchar(500) ReviewerNotes
    }

    SalaryConfigurations {
        int Id PK
        nvarchar(100) ConfigName
        bit IsActive
        decimal(5_2) BasicPercent
        decimal(5_2) HraPercent
    }

    SalaryComponents {
        int Id PK
        int SalaryConfigurationId FK
        nvarchar(100) Name
        nvarchar(20) ComponentType
    }

    PayrollRuns {
        int Id PK
        nvarchar(7) PayrollMonth UK
        nvarchar(20) Status
        int ProcessedByUserId FK_Nullable
    }

    Payslips {
        int Id PK
        int PayrollRunId FK
        int EmployeeId FK
        decimal(18_2) GrossEarnings
        decimal(18_2) NetPay
    }
```

---

## 2. Table Descriptions & Constraints

| Table | Purpose | Key Constraints |
|---|---|---|
| `Roles` | Stores all 6 recognized roles (`Admin`, `Doctor`, `Nurse`, `FrontDesk`, `BillingStaff`, `Patient`) | PK `Id`, Unique index on `Name` |
| `Users` | Stores staff/user accounts with BCrypt `PasswordHash` | PK `Id`, FK `RoleId -> Roles.Id` (`Restrict`), Unique indexes on `Username` and `Email` |
| `Patients` | Stores registered patient demographics | PK `Id`, Unique index on `PatientCode` (`PAT-YYYY-XXXX`), Index on `Email` |
| `InsuranceDetails` | Stores patient insurance policies used in pre-authorizations | PK `Id`, FK `PatientId -> Patients.Id` (`Cascade`), Unique composite index on `(PatientId, PolicyNumber)` |
| `PreAuthorizations` | Stores pre-authorization requests initiated by Front Desk | PK `Id`, Unique index on `RequestNumber` (`PA-YYYY-XXXX`), `EstimatedCost` as `decimal(18,2)`, FKs to `Patients` and `InsuranceDetails` (`Restrict`) |
| `PreAuthorizationDocuments` | Metadata for uploaded supporting documents stored safely on disk | PK `Id`, FK `PreAuthorizationId -> PreAuthorizations.Id` (`Cascade`) |
| `Departments` | Hospital organizational departments (7 seeded defaults) | PK `Id`, Unique index on `Name` |
| `Employees` | Staff directory records with optional login link (`UserId`) | PK `Id`, Unique `EmployeeCode`, filtered unique `Email` and `UserId`, FK `DepartmentId -> Departments.Id` (`NoAction`) |
| `Holidays` | Public holiday calendar dates excluded from working leave days | PK `Id`, Unique index on `Date` |
| `AttendanceRecords` | Daily staff attendance punches, overrides, and leave sync rows | PK `Id`, Unique composite index on `(EmployeeId, Date)`, `WorkedHours` as `decimal(5,2)`, FK `EmployeeId` (`Cascade`) |
| `LeaveRequests` | Employee leave requests and Admin approval/rejection audit | PK `Id`, FK `EmployeeId` (`Cascade`), FK `ReviewedByUserId -> Users.Id` (`SetNull`), Index `(Status, FromDate)` |
| `SalaryConfigurations` | Configurable payroll rule templates (Basic %, HRA %, OT, Night Allowance, PF/ESI/PT/TDS) | PK `Id`, percentage & deduction threshold decimals |
| `SalaryComponents` | Custom earnings/deductions under `SalaryConfigurations` | PK `Id`, FK `SalaryConfigurationId` (`Cascade`) |
| `PayrollRuns` | Monthly payroll batch summary (`Draft` -> `Locked` -> `Approved` -> `Disbursed`) | PK `Id`, Unique `PayrollMonth` (`YYYY-MM`), FK `ProcessedByUserId -> Users.Id` (`SetNull`) |
| `Payslips` | Immutable historical employee payslip snapshot per `PayrollRun` | PK `Id`, Unique `(PayrollRunId, EmployeeId)`, FKs to `PayrollRuns` (`Cascade`) and `Employees` (`NoAction`) |

---

## 3. Relationships Explained

1. **`Roles` (1) → `Users` (Many)**
   Each user is assigned exactly one role via `Users.RoleId`. `DeleteBehavior.Restrict` prevents accidentally deleting a role that still has users assigned.
2. **`Patients` (1) → `InsuranceDetails` (Many)**
   A patient can have one or more insurance policies (`InsuranceDetails.PatientId`). The unique composite index `(PatientId, PolicyNumber)` prevents duplicating the same policy number for the same patient.
3. **`Patients` (1) → `PreAuthorizations` (Many)**
   Each pre-authorization request belongs to an existing registered patient (`PreAuthorizations.PatientId`). `DeleteBehavior.Restrict` protects historical request records.
4. **`InsuranceDetails` (1) → `PreAuthorizations` (Many)**
   Each pre-authorization references the `InsuranceDetail` record (`PreAuthorizations.InsuranceDetailId`) used for that request.
5. **`PreAuthorizations` (1) → `PreAuthorizationDocuments` (Many)**
   A pre-authorization request may have zero or more uploaded supporting documents. Deleting a pre-authorization cascades to its document metadata rows.
6. **`Departments` (1) → `Employees` (Many)**
   Every employee belongs to one hospital department via `Employees.DepartmentId` (`NoAction` protects departments with assigned employees).
7. **`Users` (0..1) ↔ `Employees` (0..1)**
   `Employees.UserId` is nullable with a filtered unique index (`WHERE UserId IS NOT NULL`), allowing employees without login credentials to exist cleanly while reusing `Users` when linked (`SetNull` on delete).
8. **`Employees` (1) → `AttendanceRecords` (Many)**
   Stores one attendance record per employee per date via unique index `(EmployeeId, Date)`.
9. **`Employees` (1) → `LeaveRequests` (Many) & `Users` (0..1) → `LeaveRequests` (Many)**
   Tracks employee leave submissions (`EmployeeId`, `Cascade`) and optional Admin reviewer (`ReviewedByUserId`, `SetNull`).
10. **`SalaryConfigurations` (1) → `SalaryComponents` (Many)**, **`PayrollRuns` (1) → `Payslips` (Many)**, and **`Employees` (1) → `Payslips` (Many)**
   Complete Payroll & Salary Setup schema queried and updated transactionally through `SalarySetupRepository` and `PayrollRepository` via Dapper.

---

## 4. Microservices Logical Schemas (Stage A in `HealthcareManagementDb`)

Following the microservices extraction, all data remains safely inside `HealthcareManagementDb` with Stage A logical schema ownership and zero physical database split:

| Microservice | Schema & Tables / Storage | ORM | Migration / Seeding Tracking |
|---|---|---|---|
| **CareBridge.IdentityService** | `dbo.Roles`, `dbo.Users`, `auth.AuditLogs`, `auth.PracticeSettings` | EF Core 8 | Auto schema creation + idempotent `IdentitySeeder` (6 roles, 6 dev users, Practice Settings) |
| **CareBridge.PatientService** | `dbo.Patients` (including `Status`, `UserId`), `dbo.InsuranceDetails` | EF Core 8 | Preserved `InitialCreate` + `AddPatientPortalColumns` |
| **CareBridge.AppointmentService** | `appt.Appointments`, `appt.DoctorSchedules` | EF Core 8 | `InitialAppointmentSchema` (`__EFMigrationsHistory_Appointment`) |
| **CareBridge.ClinicalService** | `clinical.Encounters`, `clinical.Vitals`, `clinical.SoapNotes`, `clinical.SoapNoteAmendments`, `clinical.Prescriptions` | EF Core 8 | `InitialClinicalSchema` (`__EFMigrationsHistory_Clinical`) |
| **CareBridge.BillingService** | `dbo.PreAuthorizations`, `dbo.PreAuthorizationDocuments`, `billing.Claims`, `billing.ClaimPayments` | EF Core 8 | `InitialBillingSchema` (`__EFMigrationsHistory_Billing`) |
| **CareBridge.HrmsService** | `dbo.Departments`, `dbo.Employees`, `dbo.Holidays`, `dbo.AttendanceRecords`, `dbo.LeaveRequests`, `dbo.SalaryConfigurations`, `dbo.SalaryComponents`, `dbo.PayrollRuns`, `dbo.Payslips` | **Dapper 2.1.100** | `AddHrmsFoundation` / `Database/Scripts/` + Dapper `HrmsDbSeeder` |
| **ml-service (`:5107`)** | `ml-service/data/absenteeism_dataset.csv` + `models/absenteeism_model.joblib` *(no extra SQL tables added; read-only live attendance counts come from `dbo.Employees` & `dbo.AttendanceRecords` via `HrmsService`)* | Pandas + scikit-learn (`Joblib`) | `python training/train_model.py` (`ml-service`) |
