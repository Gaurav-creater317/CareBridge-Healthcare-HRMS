# API Documentation

**Base URL (Development):** `http://localhost:5122/api`  
**Swagger UI:** `http://localhost:5122/swagger`

All protected endpoints require an `Authorization: Bearer <jwt_token>` header issued by `POST /api/auth/login` (`FrontDesk` role for Front Desk APIs, `Admin` role for HRMS APIs).

---

## 1. Authentication

### `POST /api/auth/login`
- **Access:** Public (`[AllowAnonymous]`)
- **Request Body:**
```json
{
  "usernameOrEmail": "frontdesk",
  "password": "FrontDesk@123"
}
```
- **Response (`200 OK`):**
```json
{
  "token": "<jwt-token>",
  "expiresAt": "2026-12-05T22:00:00Z",
  "user": {
    "id": 1,
    "fullName": "Sarah Jenkins",
    "username": "frontdesk",
    "email": "frontdesk@healthcare.local",
    "role": "FrontDesk"
  }
}
```
- **Error Responses:** `401 Unauthorized` on invalid credentials.

### `GET /api/auth/me`
- **Access:** Authenticated (`[Authorize]`)
- **Response (`200 OK`):** Returns the authenticated `CurrentUserDto`.

---

## 2. Front Desk Dashboard

### `GET /api/dashboard/frontdesk`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Response (`200 OK`):**
```json
{
  "totalRegisteredPatients": 3,
  "todaysRegistrations": 3,
  "pendingPreAuthorizations": 0,
  "totalPreAuthorizations": 0,
  "recentPatients": [ ... ],
  "weeklyRegistrations": [
    { "dateLabel": "Nov 29", "count": 0 },
    ...
  ]
}
```

---

## 3. Patients (Registration & Demographics)

### `POST /api/patients`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Request Body (`CreatePatientDto`):**
```json
{
  "firstName": "Elena",
  "lastName": "Rostova",
  "dateOfBirth": "1990-08-14",
  "gender": "Female",
  "phoneNumber": "555-0188",
  "email": "elena.rostova.synthetic@example.test",
  "address": "742 Evergreen Terrace",
  "city": "Denver",
  "state": "CO",
  "postalCode": "80202",
  "bloodGroup": "A+",
  "emergencyContactName": "Viktor Rostov",
  "emergencyContactNumber": "555-0189"
}
```
- **Responses:** `201 Created` (`PatientResponseDto`), `400 Bad Request` (validation errors), `409 Conflict` (duplicate patient detected).

### `GET /api/patients`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Query Parameters:** `page` (default `1`), `pageSize` (default `10`, max `50`), `search`, `sortBy` (`createdAt`, `name`, `patientCode`, `dateOfBirth`), `sortDir` (`asc`, `desc`).
- **Response (`200 OK`):** `PagedResultDto<PatientResponseDto>`.

### `GET /api/patients/search?query={term}`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Response (`200 OK`):** Array of matching `PatientResponseDto` (matches Patient ID, name, or phone number).

### `GET /api/patients/{id}`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Responses:** `200 OK` (`PatientResponseDto`), `404 Not Found`.

### `PUT /api/patients/{id}`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Request Body (`UpdatePatientDto`):** Same fields as `CreatePatientDto`.
- **Responses:** `200 OK` (`PatientResponseDto`), `400 Bad Request`, `404 Not Found`, `409 Conflict`.

---

## 4. AI-Assisted Registration

### `POST /api/ai-registration/extract`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Content-Type:** `multipart/form-data` with field `file` (`.txt`, `.json`, `.csv`, `.pdf`, `.png`, `.jpg`, `.jpeg`; max `5 MB`).
- **Response (`200 OK`):** `AiExtractResponseDto` containing `isFallbackMode`, `extractionMethod`, `notice`, and extracted patient demographic fields for review before submitting to `POST /api/patients`.

---

## 5. Pre-Authorization

### `POST /api/preauthorizations`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Content-Type:** `multipart/form-data`
- **Form Fields:** `patientId`, `insuranceProvider`, `insurancePolicyNumber`, `policyHolderName`, `requestedProcedure`, `reasonForRequest`, `estimatedCost`, `requestDate`, `additionalNotes` (optional), `supportingDocuments` (optional multiple files: `.pdf`, `.png`, `.jpg`, `.jpeg`, `.txt`, max 5 files, 5 MB each).
- **Responses:** `201 Created` (`PreAuthorizationResponseDto` with `status: "Pending"` and generated `requestNumber`), `400 Bad Request`, `404 Not Found` (invalid patient).

### `GET /api/preauthorizations`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Query Parameters:** `page`, `pageSize`, `search`, `patientId`.
- **Response (`200 OK`):** `PagedResultDto<PreAuthorizationResponseDto>`.

### `GET /api/preauthorizations/{id}`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Responses:** `200 OK` (`PreAuthorizationResponseDto`), `404 Not Found`.

### `GET /api/preauthorizations/{id}/documents/{docId}`
- **Access:** `[Authorize(Roles = "FrontDesk")]`
- **Responses:** `200 OK` (binary file stream), `404 Not Found`.

---

## 6. HRMS Employee Management (`Admin` Role)

### `GET /api/employees`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Query Parameters:** `page`, `pageSize`, `search` (EmployeeCode or name), `departmentId`, `status` (`Active`, `Inactive`, `OnLeave`, `Resigned`).
- **Response (`200 OK`):** `PagedResultDto<EmployeeResponseDto>`.

### `GET /api/employees/departments`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Response (`200 OK`):** List of active departments (`DepartmentDto[]`).

### `GET /api/employees/{id}`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Responses:** `200 OK` (`EmployeeResponseDto`), `404 Not Found`.

### `POST /api/employees`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Request Body:** `CreateEmployeeDto` (`employeeCode`, `firstName`, `lastName`, `email`, `phone`, `designation`, `departmentId`, `shift`, `monthlyGrossSalary`, `dateOfJoining`, `employmentStatus`, optional `userId`).
- **Responses:** `201 Created`, `400 Bad Request`, `409 Conflict` (duplicate EmployeeCode or email).

### `PUT /api/employees/{id}`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Request Body:** `UpdateEmployeeDto`.
- **Responses:** `200 OK`, `400 Bad Request`, `404 Not Found`, `409 Conflict`.

### `PATCH /api/employees/{id}/status`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Request Body:** `{ "employmentStatus": "Active" | "Inactive" | "OnLeave" | "Resigned" }`.
- **Responses:** `200 OK`, `400 Bad Request`, `404 Not Found`.

---

## 7. HRMS Attendance Management (`Admin` Role)

### `GET /api/hrms/attendance`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Query Parameters:** `date` (`YYYY-MM-DD`), `search`, `departmentId`, `status` (`Present`, `Absent`, `HalfDay`, `PaidLeave`, `NotMarked`).
- **Response (`200 OK`):** `AttendanceOverviewResponseDto` (summary counts + daily items).

### `GET /api/hrms/attendance/range` & `GET /api/hrms/attendance/employee/{employeeId}` & `GET /api/hrms/attendance/{id}`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Responses:** `200 OK`, `400 Bad Request`, `404 Not Found`.

### `GET /api/hrms/attendance/monthly-summary`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Query Parameters:** `employeeId`, `year`, `month`.
- **Response (`200 OK`):** `MonthlyAttendanceSummaryDto` (totals + day-by-day calendar with `Holiday` & `WeeklyOff`).

### `POST /api/hrms/attendance/check-in` & `POST /api/hrms/attendance/check-out`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Behavior:** Records check-in (`Present`, shift late check: `> 09:15` Day / `> 21:15` Night) or check-out (computes `WorkedHours` including overnight Night shift up to 16h; blocks out-of-shift-window times).
- **Responses:** `201 Created` / `200 OK`, `400 Bad Request`, `404 Not Found`, `409 Conflict` (duplicate punch).

### `POST /api/hrms/attendance` & `PUT /api/hrms/attendance/{id}`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Behavior:** Manual mark or regularize attendance (`IsManualOverride = true`).

### `POST /api/hrms/attendance/import` & `GET /api/hrms/attendance/export`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Behavior:** Atomic bulk `.csv` import (`EmployeeCode,Date,Status,CheckInTime,CheckOutTime,Remarks`) and filtered `.csv` export.

---

## 8. HRMS Leave Requests Management (`Admin` Role)

### `GET /api/hrms/leaves`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Query Parameters:** `search`, `departmentId`, `leaveType` (`Sick`, `Casual`, `Earned`, `Unpaid`), `status` (`Pending`, `Approved`, `Rejected`), `fromDate`, `toDate`.
- **Response (`200 OK`):** `LeaveListResponseDto` (total/pending/approved/rejected counts + filtered `LeaveRequestDto[]`).

### `GET /api/hrms/leaves/{id}`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Responses:** `200 OK` (`LeaveRequestDto`), `404 Not Found`.

### `POST /api/hrms/leaves`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Request Body:** `CreateLeaveRequestDto` (`employeeId`, `leaveType`, `fromDate`, `toDate`, `reason`).
- **Behavior:** Validates active employee, working days excluding Sundays & `Holidays`, and prevents overlapping `Pending`/`Approved` requests.
- **Responses:** `201 Created`, `400 Bad Request`, `404 Not Found`, `409 Conflict`.

### `PUT /api/hrms/leaves/{id}/approve`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Request Body:** `ApproveLeaveRequestDto` (optional `reviewerNotes`).
- **Behavior:** Atomically approves a `Pending` request inside a SQL Server transaction and marks unmarked eligible working days as `PaidLeave` in `AttendanceRecords` (preserving existing `Present`/manual attendance rows).
- **Responses:** `200 OK` (`LeaveApprovalResultDto`), `404 Not Found`, `409 Conflict`.

### `PUT /api/hrms/leaves/{id}/reject`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Request Body:** `RejectLeaveRequestDto` (required `reviewerNotes`).
- **Behavior:** Atomically rejects a `Pending` request without modifying `AttendanceRecords`.
- **Responses:** `200 OK` (`LeaveRequestDto`), `400 Bad Request`, `404 Not Found`, `409 Conflict`.

---

## 9. HRMS Salary Setup Management (`Admin` Role)

### `GET /api/hrms/salary-configuration` & `PUT /api/hrms/salary-configuration`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Behavior:** Reads or updates the active `SalaryConfiguration` (`BasicPercent`, `HraPercent`, `OtStartsAfterHours`, `OtMultiplier`, `NightShiftAllowance`, plus `PF`, `ESI`, `ProfessionalTax`, and `TDS` enable/rate/limit fields). Enforces `BasicPercent + HraPercent <= 100%`.
- **Responses:** `200 OK` (`SalaryConfigurationDto`), `400 Bad Request`.

### `GET /api/hrms/salary-components` & `GET /api/hrms/salary-components/{id}`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Query Parameters:** `search`, `componentType` (`Earning`, `Deduction`), `isActive` (`true`, `false`).
- **Responses:** `200 OK`, `400 Bad Request`, `404 Not Found`.

### `POST /api/hrms/salary-components`, `PUT /api/hrms/salary-components/{id}`, & `PATCH /api/hrms/salary-components/{id}/status`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Behavior:** Creates/updates custom salary components (`Fixed` or `PercentOfGross`, `<= 100%` for percentage mode), blocks duplicate component names (`409 Conflict`), and toggles `IsActive`.
- **Responses:** `201 Created` / `200 OK`, `400 Bad Request`, `404 Not Found`, `409 Conflict`.

### `GET /api/hrms/employee-salaries` & `PATCH /api/hrms/employee-salaries/{employeeId}`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Behavior:** Lists existing employees with `MonthlyGrossSalary` and derived Basic/HRA/Special Allowance breakdown, and updates an employee's `MonthlyGrossSalary` in `dbo.Employees`.
- **Responses:** `200 OK`, `400 Bad Request`, `404 Not Found`.

---

## 10. HRMS Payroll & Payslips Management (`Admin` Role)

### `GET /api/hrms/payroll` & `GET /api/hrms/payroll/{id}`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Query Parameters:** `year`, `month`, `status` on list; `search`, `departmentId` on `{id}` details.
- **Responses:** `200 OK`, `400 Bad Request`, `404 Not Found`.

### `POST /api/hrms/payroll/generate` & `POST /api/hrms/payroll/{id}/recalculate`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Behavior:** Generates a new `Draft` payroll run + immutable employee `Payslips` inside a SQL Server transaction (`409 Conflict` if period already exists); `recalculate` refreshes a `Draft` run (`409 Conflict` once `Locked`).
- **Responses:** `201 Created` / `200 OK`, `400 Bad Request`, `404 Not Found`, `409 Conflict`.

### `PUT /api/hrms/payroll/{id}/lock`, `approve`, & `disburse`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Behavior:** Enforces strictly forward atomic workflow transitions (`Draft -> Locked -> Approved -> Disbursed`).
- **Responses:** `200 OK` (`PayrollRunDto`), `404 Not Found`, `409 Conflict`.

### `GET /api/hrms/payroll/{id}/payslips`, `GET /api/hrms/payslips`, `GET /api/hrms/payslips/{id}`, & `GET /api/hrms/payslips/{id}/download`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Behavior:** Lists/searches historical payslips (`year`, `month`, `departmentId`, `search`), returns full payslip breakdown, or streams generated `%PDF-1.4` binary (`application/pdf`).
- **Responses:** `200 OK`, `400 Bad Request`, `404 Not Found`.

---

## 11. HRMS Dashboard (`Admin` Role)

### `GET /api/hrms/dashboard/summary`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Query Parameters:** Optional `date` (`YYYY-MM-DD`, defaults to current UTC business date).
- **Behavior:** Returns read-only live SQL Server aggregations across `employeeSummary`, `todayAttendanceSummary`, `departmentAttendanceSummary`, `pendingLeaveSummary`, `latestPayrollSummary`, `attentionAlerts`, and `isHolidayToday` / `isWeeklyOffToday` flags.
- **Responses:** `200 OK` (`HrmsDashboardSummaryDto`), `401 Unauthorized`, `403 Forbidden`.

### `POST /api/hrms/dashboard/ai-insights`
- **Access:** `[Authorize(Roles = "Admin")]`
- **Request Body (`HrmsAiInsightsRequestDto`, optional):** `{ "date": "2026-12-29", "question": "Which departments need attendance attention today?" }` (`question` max 300 chars).
- **Behavior:** Reads live SQL Server HRMS summary via Dapper (`IHrmsDashboardService`), constructs a non-PII metric snapshot, queries Groq LLM via `GroqChatClient` (or returns deterministic local rule fallback when no Groq key is configured), and returns executive summary, highlights, recommendations, overall status, and model badge.
- **Responses:** `200 OK` (`HrmsAiInsightsResponseDto`), `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.
