# Database Design

The database (`HealthcareManagementDb`) is created using **Entity Framework Core Code First** targeting **Microsoft SQL Server**. All entities inherit `Id`, `CreatedAt`, and `UpdatedAt` from `BaseEntity`, and timestamps are automatically maintained in `ApplicationDbContext.SaveChangesAsync`.

---

## 1. Entity-Relationship Diagram

```mermaid
erDiagram
    Roles ||--o{ Users : "has many"
    Patients ||--o{ InsuranceDetails : "holds"
    Patients ||--o{ PreAuthorizations : "requests"
    InsuranceDetails ||--o{ PreAuthorizations : "covers"
    PreAuthorizations ||--o{ PreAuthorizationDocuments : "attaches"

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
```

---

## 2. Table Descriptions & Constraints

| Table | Purpose | Key Constraints |
|---|---|---|
| `Roles` | Stores recognized roles (`Doctor`, `Patient`, `Admin`, `FrontDesk`) | PK `Id`, Unique index on `Name` |
| `Users` | Stores staff/user accounts with BCrypt `PasswordHash` | PK `Id`, FK `RoleId -> Roles.Id` (`Restrict`), Unique indexes on `Username` and `Email` |
| `Patients` | Stores registered patient demographics | PK `Id`, Unique index on `PatientCode` (`PAT-YYYY-XXXX`), Index on `Email` |
| `InsuranceDetails` | Stores patient insurance policies used in pre-authorizations | PK `Id`, FK `PatientId -> Patients.Id` (`Cascade`), Unique composite index on `(PatientId, PolicyNumber)` |
| `PreAuthorizations` | Stores pre-authorization requests initiated by Front Desk | PK `Id`, Unique index on `RequestNumber` (`PA-YYYY-XXXX`), `EstimatedCost` as `decimal(18,2)`, FKs to `Patients` and `InsuranceDetails` (`Restrict`) |
| `PreAuthorizationDocuments` | Metadata for uploaded supporting documents stored safely on disk | PK `Id`, FK `PreAuthorizationId -> PreAuthorizations.Id` (`Cascade`) |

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

---

## 4. EF Core Migration Commands

Run from the `backend/` folder:

```bash
# Add a new migration (InitialCreate is already generated)
dotnet ef migrations add <MigrationName> --project HealthcareManagement.Infrastructure --startup-project HealthcareManagement.API --output-dir Migrations

# Apply migrations to SQL Server
dotnet ef database update --project HealthcareManagement.Infrastructure --startup-project HealthcareManagement.API
```
