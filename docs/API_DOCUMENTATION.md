# API Documentation

**Base URL (Development):** `http://localhost:5122/api`  
**Swagger UI:** `http://localhost:5122/swagger`

All Front Desk endpoints require an `Authorization: Bearer <jwt_token>` header issued by `POST /api/auth/login` for a user with the `FrontDesk` role.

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
