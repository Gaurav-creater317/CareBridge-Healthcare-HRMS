# CareBridge Healthcare Management System (Front Desk Module)

A clean, beginner-friendly full-stack healthcare management application built with **ASP.NET Core Web API (.NET 8)**, **Entity Framework Core**, **Microsoft SQL Server**, and **React (Vite + Tailwind CSS)**.

---

## Project Scope

This application defines the four recognized platform roles in its architecture (`Doctor`, `Patient`, `Admin`, and `FrontDesk`) for future extensibility, while **fully implementing only the Front Desk module** as assigned:

1. **Front Desk Authentication & Role Protection** (JWT + BCrypt password hashing)
2. **Front Desk Dashboard** (Live SQL Server statistics, 7-day intake chart, quick actions, recent registrations)
3. **Patient Registration**
   - **Manual Registration** (Full demographic form, frontend & backend validation, unique Patient ID generation, duplicate detection)
   - **AI-Assisted Registration** (Document upload, `IAiDocumentExtractorService` abstraction, real `.txt`/`.json`/`.csv` parsing + documented synthetic fallback for image/PDF files when no external AI key is configured, mandatory Front Desk review & confirmation before saving)
4. **Patient Demographics** (Paginated directory, search by Patient ID / name / phone, sorting, patient profile view, edit demographics)
5. **Pre-Authorization** (Select registered patient, capture insurance & procedure details, optional supporting document upload, unique request number generation, `Pending` initial status, request list & detail modal)

---

## Technology Stack

| Layer        | Technologies                                                                                                              |
| ------------ | ------------------------------------------------------------------------------------------------------------------------- |
| **Frontend** | React 19, Vite 8, JavaScript, React Router DOM, Axios, React Hook Form, Tailwind CSS v4, Lucide React, Recharts           |
| **Backend**  | C#, ASP.NET Core Web API (.NET 8), Entity Framework Core 8, JWT Bearer Authentication, BCrypt.Net-Next, Swagger / OpenAPI |
| **Database** | Microsoft SQL Server (EF Core Code First & Migrations)                                                                    |

---

## Folder Structure

```text
Healthcare Management/
├── backend/
│   ├── HealthcareManagement.sln
│   ├── HealthcareManagement.Domain/          # Entities, Enums, BaseEntity
│   ├── HealthcareManagement.Application/     # DTOs, Service Interfaces, Services, Validators, Exceptions
│   ├── HealthcareManagement.Infrastructure/  # ApplicationDbContext, Configurations, Repositories, Migrations, Seeder, AI/Storage/Auth services
│   └── HealthcareManagement.API/             # Controllers, Middleware, Extensions, Configurations, Program.cs, appsettings.json
├── frontend/
│   ├── src/
│   │   ├── assets/
│   │   ├── components/                       # common/, layout/, forms/
│   │   ├── context/                          # AuthContext, ToastContext
│   │   ├── hooks/                            # useToast, useDebounce
│   │   ├── layouts/                          # FrontDeskLayout
│   │   ├── pages/                            # auth/Login.jsx & frontdesk/*
│   │   ├── routes/                           # AppRoutes.jsx
│   │   ├── services/                         # api.js, authService.js, dashboardService.js, patientService.js, preAuthorizationService.js
│   │   └── utils/                            # dateUtils.js, validationRules.js
│   ├── .env
│   └── package.json
├── docs/
│   ├── PROJECT_ARCHITECTURE.md
│   ├── DATABASE_DESIGN.md
│   ├── API_DOCUMENTATION.md
│   └── SETUP_GUIDE.md
└── README.md
```

---

## Quick Start

### 1. Backend Setup

```bash
cd backend
dotnet restore HealthcareManagement.sln
dotnet ef database update --project HealthcareManagement.Infrastructure --startup-project HealthcareManagement.API
cd HealthcareManagement.API
dotnet run --launch-profile http
```

- API URL: `http://localhost:5122`
- Swagger UI: `http://localhost:5122/swagger`

### 2. Frontend Setup

```bash
cd frontend
npm install
npm run dev
```

- Frontend URL: `http://localhost:5173`

### 3. Development Login Credentials

On first startup, `DbSeeder` creates the four roles (`Doctor`, `Patient`, `Admin`, `FrontDesk`) and a development Front Desk user:

- **Username:** `frontdesk` (or email `frontdesk@healthcare.local`)
- **Password:** `FrontDesk@123`

> **Note:** Credentials are never hardcoded in React. Replace the development JWT secret in `backend/HealthcareManagement.API/appsettings.json` (or via environment variables) before any non-local deployment.

---

## Documentation Index

- [Project Architecture & Module Guide](docs/PROJECT_ARCHITECTURE.md)
- [Database Design & ER Diagram](docs/DATABASE_DESIGN.md)
- [API Documentation](docs/API_DOCUMENTATION.md)
- [Setup & Testing Guide](docs/SETUP_GUIDE.md)

---

## Current Limitations

- Only the **Front Desk** role workflow is implemented; `Doctor`, `Patient`, and `Admin` roles exist in the database and enum structure as placeholders for future phases.
- **AI-Assisted Registration** uses a local key-value/JSON parser for `.txt`, `.csv`, and `.json` files and a clearly labeled synthetic demo fallback for binary images/PDFs when `AiServiceSettings:ApiKey` is empty.
- # **Pre-Authorization** requests remain in `Pending` status without external insurance clearinghouse integration.
  =======
