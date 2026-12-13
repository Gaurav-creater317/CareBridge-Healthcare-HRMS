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

When `HealthcareManagement.API` starts, `Program.cs` also runs `MigrateAsync()` and `DbSeeder.SeedAsync()`:
- Seeds the 4 roles (`Doctor`, `Patient`, `Admin`, `FrontDesk`)
- Seeds the development Front Desk user (`frontdesk` / `FrontDesk@123`)
- Seeds 3 synthetic sample patients if the `Patients` table is empty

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

- **Username:** `frontdesk` (or `frontdesk@healthcare.local`)
- **Password:** `FrontDesk@123`

---

## 6. Verification Checklist

1. **Unauthorized Access:** Open `http://localhost:5173/frontdesk/dashboard` while logged out -> redirects to `/login`. Calling `GET http://localhost:5122/api/dashboard/frontdesk` without a JWT returns `401 Unauthorized`.
2. **Front Desk Login:** Sign in with `frontdesk` / `FrontDesk@123` -> navigates to `/frontdesk/dashboard`.
3. **Dashboard Statistics:** Confirm counts and recent registrations match SQL Server data.
4. **Manual Patient Registration:** Submit `/frontdesk/register` -> verifies validation, assigns `PAT-YYYY-XXXX`, persists in SQL Server, and blocks duplicate email/identity with `409 Conflict`.
5. **AI-Assisted Registration:** Open `/frontdesk/ai-register`, click **Download Synthetic Sample (.txt)**, upload it, click **Extract Patient Details**, review/edit the populated form, and click **Confirm & Register Patient**.
6. **Patient Demographics:** Search by Patient ID, name, or phone number on `/frontdesk/patients`; test sorting and pagination; open Patient Details and Edit Demographics.
7. **Pre-Authorization:** Open `/frontdesk/preauthorization`, select an existing patient, fill insurance/procedure/cost details, optionally attach a document, submit (`PA-YYYY-XXXX`, status `Pending`), and inspect/download from the submitted requests table.
