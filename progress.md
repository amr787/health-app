# AI Health Vault — Progress & Source of Truth

> **Generated:** 2026-02-28  
> **Purpose:** Single reference document for starting Phase 5. Contains everything needed without re-scanning the backend folder.

---

## 1. Summary Table

| Phase                                 | Status         | Features Implemented                                                                                                                                                                                                                                                                                                                                                      | Key File Paths                                                                                                                                                                                                                                                                                                                                                                                          |
| ------------------------------------- | -------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **0 – Setup**                         | ✅ Complete    | Project structure (Domain / Application / Infrastructure / API), Firebase init, DI wiring, Serilog logging, appsettings                                                                                                                                                                                                                                                   | `backend/API/Program.cs`<br>`backend/API/appsettings.json`                                                                                                                                                                                                                                                                                                                                              |
| **1 – Authentication**                | ✅ Complete    | Firebase user creation, custom JWT claims (role, userId, email, bloodType / specialty), JWT middleware, patient & doctor registration endpoints, test login/verify endpoints                                                                                                                                                                                              | `backend/Infrastructure/Firebase/FirebaseAuthProvider.cs`<br>`backend/Infrastructure/Firebase/FirebaseClaimsManager.cs`<br>`backend/Infrastructure/Services/AuthenticationService.cs`<br>`backend/Infrastructure/Services/TokenService.cs`<br>`backend/API/Middleware/JwtAuthenticationMiddleware.cs`<br>`backend/API/Controllers/AuthController.cs`<br>`backend/API/Controllers/AuthTestController.cs` |
| **2 – Patient Profile**               | ✅ Complete    | GET / PUT patient profile, PUT medical history, Serilog structured logging, email immutability enforced                                                                                                                                                                                                                                                                   | `backend/Infrastructure/Services/PatientService.cs`<br>`backend/API/Controllers/PatientController.cs`<br>`backend/Infrastructure/Repositories/UserRepository.cs`                                                                                                                                                                                                                                        |
| **3 – Doctor Profile**                | ✅ Complete    | GET / PUT doctor profile (name, phone, clinicAddress, consultationFee), PUT accepting-appointments toggle (updates Firestore + Firebase claims), ScheduleValidator utility, default schedule created at registration                                                                                                                                                      | `backend/Infrastructure/Services/DoctorService.cs`<br>`backend/API/Controllers/DoctorController.cs`<br>`backend/Application/Utilities/ScheduleValidator.cs`                                                                                                                                                                                                                                             |
| **4 – Schedule Management**           | ✅ Complete    | PUT schedule (full replace with future-appointment guard), PUT capacity (single-day, blocks same-day edits, validates against existing appointment count), GET available slots                                                                                                                                                                                            | `backend/Infrastructure/Services/DoctorService.cs` (`UpdateDoctorScheduleAsync`, `UpdateDoctorCapacityAsync`, `GetAvailableSlotsAsync`)<br>`backend/API/Controllers/DoctorController.cs` (`PUT /api/doctor/schedule`, `PUT /api/doctor/capacity`)<br>`backend/Application/Utilities/ScheduleSlotCalculator.cs`<br>`backend/Application/Utilities/AppointmentValidator.cs` (`ValidateCapacityUpdate`)    |
| **4 – Appointment Booking (Patient)** | ✅ Complete    | Book appointment (date-only, queue number assigned, capacity + double-booking validation, patientDataSnapshot stored), GET upcoming appointments, GET appointment history, POST cancel appointment (patient)                                                                                                                                                              | `backend/Infrastructure/Services/PatientService.cs` (`BookAppointmentAsync`, `GetUpcomingAppointmentsAsync`, `GetAppointmentHistoryAsync`, `CancelAppointmentAsync`)<br>`backend/API/Controllers/PatientController.cs`<br>`backend/Infrastructure/Repositories/AppointmentRepository.cs`<br>`backend/Application/Utilities/QueueManager.cs`<br>`backend/Application/Utilities/AppointmentValidator.cs`  |
| **4 – Doctor Cancellation**           | ✅ Complete    | POST cancel appointment (doctor), validates ownership and PENDING status, logs audit entry                                                                                                                                                                                                                                                                                | `backend/Infrastructure/Services/DoctorService.cs` (`CancelAppointmentAsync`)<br>`backend/API/Controllers/DoctorController.cs` (`POST /api/doctor/appointments/cancel`)                                                                                                                                                                                                                                 |
| **5 – Doctor Search**                 | ✅ Complete    | `SearchDoctorsAsync` + `GetDoctorDetailAsync` implemented in `DoctorService`. Exposed via `GET /api/doctors?specialty=` (case-insensitive, in-memory filter) and `GET /api/doctors/{doctorId}`. Dedicated `DoctorsController` created. `SearchDoctorsAsync` removed from `IPatientService`/`PatientService`. `GET /api/patient/doctors` removed from `PatientController`. | `backend/Infrastructure/Services/DoctorService.cs` (`SearchDoctorsAsync`, `GetDoctorDetailAsync`)<br>`backend/Infrastructure/Repositories/UserRepository.cs` (`SearchDoctorsAsync`)<br>`backend/API/Controllers/DoctorsController.cs` (`GET /api/doctors`, `GET /api/doctors/{doctorId}`)                                                                                                               |
| **6 – Appointment Booking**           | ✅ Complete    | Core booking logic implemented (see Phase 4 row above). Atomic transaction not used (Firestore SetAsync, not a transaction).                                                                                                                                                                                                                                              | See Phase 4 booking rows above                                                                                                                                                                                                                                                                                                                                                                          |
| **7 – Patient Appointment Views**     | ✅ Complete    | Upcoming (PENDING, date ≥ today) and history (date < today, all statuses) implemented. Cancel flow implemented.                                                                                                                                                                                                                                                           | `backend/Infrastructure/Services/PatientService.cs`<br>`backend/API/Controllers/PatientController.cs`                                                                                                                                                                                                                                                                                                   |
| **8 – Doctor Queue Management**       | ✅ Complete    | GET today's queue, GET future appointments, PUT appointment status (PENDING → COMPLETED/NO_SHOW). Status transition validation, audit logging. Doctor can view daily queue and manage appointment outcomes.                                                                                                                                                               | `backend/Infrastructure/Services/DoctorService.cs` (`GetTodayQueueAsync`, `GetFutureAppointmentsAsync`, `UpdateAppointmentStatusAsync`)<br>`backend/API/Controllers/DoctorController.cs` (`GET /api/doctor/appointments/today`, `GET /api/doctor/appointments/future`, `PUT /api/doctor/appointments/status`)                                                                                           |
| **9 – Ratings & Reviews**             | ✅ Complete    | Rating entity, repository, service methods, API endpoints. Patients can rate completed appointments (1-5 stars + comment). Ratings update doctor's RatingScore and TotalRatings. Supports rating updates. GET endpoint for viewing doctor ratings.                                                                                                                        | `backend/Domain/Entities/Rating.cs`<br>`backend/Application/Interfaces/IRatingRepository.cs`<br>`backend/Infrastructure/Repositories/RatingRepository.cs`<br>`backend/API/Controllers/PatientController.cs` (`POST /api/patient/appointments/{id}/rate`, `GET /api/patient/doctors/{id}/ratings`)                                                                                                       |
| **10 – Polish**                       | ❌ Not Started | No custom exception classes, no Firestore indexes defined, no comprehensive input validation beyond current checks.                                                                                                                                                                                                                                                       | —                                                                                                                                                                                                                                                                                                                                                                                                       |

---

## 2. Logic Breakdown

### 2.1 Authentication Flow (Firebase + Custom Claims)

```
POST /api/auth/register/patient  OR  POST /api/auth/register/doctor
         │
         ▼
AuthController
  └─ IAuthenticationService.RegisterPatientAsync / RegisterDoctorAsync
         │
         ▼
AuthenticationService (Infrastructure/Services/AuthenticationService.cs)
  1. ValidatePatientInput / ValidateDoctorInput
       • All fields non-empty
       • Password ≥ 6 chars
       • Email format valid (MailAddress parse)
       • DateOfBirth in past (patient only)
       • ConsultationFee > 0 (doctor only)
  2. IUserRepository.CheckEmailExistsAsync
       • Queries /patients and /doctors collections for matching email (lowercase)
       • Throws InvalidOperationException if duplicate
  3. FirebaseAuthProvider.CreateUserAsync
       • Calls Firebase Admin SDK: _auth.CreateUserAsync(email, password)
       • Returns Firebase UID
  4a. (Patient) IUserRepository.CreatePatientAsync
       • Writes to /patients/{uid} in Firestore
  4b. (Doctor) CreateDefaultSchedule() + IUserRepository.CreateDoctorAsync
       • Default schedule: Mon–Fri open=true, 09:00–17:00, capacity=20
       • Sat–Sun open=false, empty times, capacity=0
       • acceptingAppointments hardcoded to false in CreateDoctorAsync
       • Writes to /doctors/{uid} in Firestore
  5. FirebaseClaimsManager.SetCustomClaimsAsync
       • Patient claims: { role:"patient", userId, email, bloodType }
       • Doctor claims:  { role:"doctor",  userId, email, specialty, acceptingAppointments:false }
       • Calls _auth.SetCustomUserClaimsAsync(uid, claims)
  6. Returns Firebase UID → AuthController returns HTTP 201
```

**JWT Middleware (every request):**

```
JwtAuthenticationMiddleware.InvokeAsync
  1. Extracts "Bearer {token}" from Authorization header
  2. Calls ITokenService.ExtractClaimsAsync(token)
       └─ TokenService calls _auth.VerifyIdTokenAsync(token)
       └─ Maps decodedToken.Claims → List<Claim>
       └─ Maps "role" claim key → ClaimTypes.Role (for [Authorize(Roles="...")])
       └─ Adds ClaimTypes.NameIdentifier = uid
  3. Sets context.User = new ClaimsPrincipal(identity)
  4. If token invalid → continues without user principal (returns 401 from controller)
```

**Token Extraction in Controllers:**

```csharp
// All protected controllers extract userId from custom claim:
var doctorId = User.FindFirst("userId")?.Value;
var patientId = User.FindFirst("userId")?.Value;
// Role enforced by [Authorize(Roles = "doctor")] or [Authorize(Roles = "patient")]
```

**AcceptingAppointments Toggle (updates both Firestore AND Firebase claims):**

```
PUT /api/doctor/accepting-appointments
  └─ DoctorService.ToggleAcceptingAppointmentsAsync
       1. GetDoctorAsync → update doctor.AcceptingAppointments
       2. UpdateDoctorAsync → Firestore update
       3. FirebaseClaimsManager.BuildDoctorClaims + add acceptingAppointments key
       4. SetCustomClaimsAsync → Firebase custom claims updated
```

---

### 2.2 Doctor Registration Flow

```
POST /api/auth/register/doctor
  Body: { email, password, name, phone, specialty, clinicAddress, consultationFee }
         │
         ▼
AuthenticationService.RegisterDoctorAsync
  1. Validate all fields (see above)
  2. Check email uniqueness across /patients + /doctors
  3. FirebaseAuthProvider.CreateUserAsync → uid
  4. CreateDefaultSchedule() → ScheduleData {
       Monday:    { open:true,  startTime:"09:00", endTime:"17:00", capacity:20 }
       Tuesday:   { open:true,  startTime:"09:00", endTime:"17:00", capacity:20 }
       Wednesday: { open:true,  startTime:"09:00", endTime:"17:00", capacity:20 }
       Thursday:  { open:true,  startTime:"09:00", endTime:"17:00", capacity:20 }
       Friday:    { open:true,  startTime:"09:00", endTime:"17:00", capacity:20 }
       Saturday:  { open:false, startTime:"",      endTime:"",      capacity:0  }
       Sunday:    { open:false, startTime:"",      endTime:"",      capacity:0  }
     }
  5. UserRepository.CreateDoctorAsync → /doctors/{uid} with:
       acceptingAppointments: false  ← hardcoded at creation
       ratingScore: 0
       totalRatings: 0
  6. FirebaseClaimsManager.BuildDoctorClaims → SetCustomClaimsAsync
  7. Return uid → HTTP 201
```

---

### 2.3 Patient Registration Flow

```
POST /api/auth/register/patient
  Body: { email, password, name, phone, bloodType, dateOfBirth }
         │
         ▼
AuthenticationService.RegisterPatientAsync
  1. Validate all fields
  2. Check email uniqueness
  3. FirebaseAuthProvider.CreateUserAsync → uid
  4. UserRepository.CreatePatientAsync → /patients/{uid} with:
       medicalHistory: ""  ← empty string default
       createdAt / updatedAt: DateTime.UtcNow
  5. FirebaseClaimsManager.BuildPatientClaims → SetCustomClaimsAsync
  6. Return uid → HTTP 201
```

---

### 2.4 Appointment Booking Flow

```
POST /api/patient/appointments/book
  Body: { doctorId, appointmentDate }
         │
         ▼
PatientService.BookAppointmentAsync
  1. GetDoctorAsync(doctorId) → 404 if not found
  2. AppointmentRepository.GetDoctorAppointmentsByDateAsync(doctorId, date)
  3. AppointmentValidator.ValidateAppointmentBooking:
       a. Date ≥ today AND ≤ today+30 days
       b. doctor.AcceptingAppointments == true
       c. schedule[dayOfWeek].Open == true
       d. activeCount (PENDING+COMPLETED+NO_SHOW) < schedule[dayOfWeek].Capacity
       e. No existing PENDING appointment for same patient+doctor+date (double-booking check)
  4. QueueManager.CalculateNextQueueNumber
       → count(PENDING+COMPLETED+NO_SHOW for that date) + 1
  5. GetPatientAsync(patientId) → build PatientDataSnapshot
  6. Create Appointment entity:
       Id = Guid.NewGuid().ToString()
       AppointmentDateTime = appointmentDate.Date (time = 00:00)
       Status = PENDING
       LastActionLog = [{ Timestamp, Action:"Booked", PerformedBy:patientId }]
  7. AppointmentRepository.CreateAppointmentAsync → /appointments/{id}
  8. Return BookAppointmentResponse (HTTP 201)
```

---

## 3. Model Snapshot

### 3.1 DoctorProfile Fields

| Field                   | Type           | Source                       | Notes                                                                |
| ----------------------- | -------------- | ---------------------------- | -------------------------------------------------------------------- |
| `Id`                    | `string`       | Firebase UID                 | Firestore document ID at `/doctors/{id}`                             |
| `Email`                 | `string`       | Registration                 | Stored lowercase; **immutable**                                      |
| `Name`                  | `string`       | Registration / updatable     |                                                                      |
| `Phone`                 | `string`       | Registration / updatable     |                                                                      |
| `Specialty`             | `string`       | Registration                 | **Immutable** after registration                                     |
| `ClinicAddress`         | `string`       | Registration / updatable     |                                                                      |
| `ConsultationFee`       | `decimal`      | Registration / updatable     | EGP; must be ≥ 0 on update, > 0 on registration                      |
| `Schedule`              | `ScheduleData` | Auto-created at registration | Dictionary keyed by day name (Monday–Sunday)                         |
| `AcceptingAppointments` | `bool`         | Default: `false`             | Toggled via separate endpoint; also stored in Firebase custom claims |
| `RatingScore`           | `decimal`      | Default: `0`                 | Calculated average; updated by rating system (Phase 9)               |
| `TotalRatings`          | `int`          | Default: `0`                 | Count of reviews                                                     |
| `CreatedAt`             | `DateTime`     | Registration                 | UTC; **immutable**                                                   |
| `UpdatedAt`             | `DateTime`     | Any update                   | UTC                                                                  |

**ScheduleData** (nested per day):

| Field       | Type     | Notes                                |
| ----------- | -------- | ------------------------------------ |
| `Open`      | `bool`   | Whether clinic is open that day      |
| `StartTime` | `string` | HH:MM 24-hour format; `""` if closed |
| `EndTime`   | `string` | HH:MM 24-hour format; `""` if closed |
| `Capacity`  | `int`    | Max patients per day; `0` if closed  |

**Firestore path:** `/doctors/{doctorId}`  
**Firestore schedule path:** nested map inside the doctor document (not a sub-collection)

---

### 3.2 PatientProfile Fields

| Field            | Type       | Source                                    | Notes                                     |
| ---------------- | ---------- | ----------------------------------------- | ----------------------------------------- |
| `Id`             | `string`   | Firebase UID                              | Firestore document ID at `/patients/{id}` |
| `Email`          | `string`   | Registration                              | Stored lowercase; **immutable**           |
| `Name`           | `string`   | Registration / updatable                  |                                           |
| `Phone`          | `string`   | Registration / updatable                  |                                           |
| `BloodType`      | `string`   | Registration / updatable                  | e.g. `"O+"`, `"AB-"`                      |
| `DateOfBirth`    | `DateTime` | Registration / updatable                  | Must be in the past                       |
| `MedicalHistory` | `string?`  | Optional; updatable via separate endpoint | Defaults to `""` at registration          |
| `CreatedAt`      | `DateTime` | Registration                              | UTC; **immutable**                        |
| `UpdatedAt`      | `DateTime` | Any update                                | UTC                                       |

**Firestore path:** `/patients/{patientId}`

---

### 3.3 Appointment Fields

| Field                 | Type                      | Notes                                                       |
| --------------------- | ------------------------- | ----------------------------------------------------------- |
| `Id`                  | `string`                  | `Guid.NewGuid().ToString()`                                 |
| `DoctorId`            | `string`                  | Firebase UID reference                                      |
| `PatientId`           | `string`                  | Firebase UID reference                                      |
| `AppointmentDateTime` | `DateTime`                | Date only (time = 00:00 UTC)                                |
| `QueueNumber`         | `int`                     | Sequential per doctor per day; gaps allowed on cancellation |
| `Status`              | `AppointmentStatus`       | `PENDING=1`, `COMPLETED=2`, `NO_SHOW=3`, `CANCELLED=4`      |
| `ConsultationFee`     | `decimal`                 | Snapshot from doctor at booking time                        |
| `PatientData`         | `PatientDataSnapshot`     | Immutable snapshot: Id, Name, Phone, BloodType, DateOfBirth |
| `DoctorName`          | `string?`                 | Snapshot                                                    |
| `DoctorSpecialty`     | `string?`                 | Snapshot                                                    |
| `DoctorAddress`       | `string?`                 | Snapshot                                                    |
| `FeeSnapshot`         | `decimal`                 | Duplicate of ConsultationFee (explicit snapshot field)      |
| `CancellationReason`  | `string?`                 | Set on cancellation                                         |
| `CancelledBy`         | `string?`                 | Format: `"patient:{uid}"` or `"doctor:{uid}"`               |
| `LastActionLog`       | `List<AppointmentAction>` | Audit trail: `{ Timestamp, Action, PerformedBy }`           |
| `CreatedAt`           | `DateTime`                | UTC                                                         |
| `UpdatedAt`           | `DateTime`                | UTC                                                         |

**Firestore path:** `/appointments/{appointmentId}`

---

## 4. Pending Tasks

### Phase 5 – Doctor Search & Discover ✅ Complete

All Phase 5 tasks are now complete. `DoctorsController` created with:

- `GET /api/doctors?specialty=` — returns accepting doctors, case-insensitive specialty filter (in-memory)
- `GET /api/doctors/{doctorId}` — returns public doctor profile regardless of accepting status
- `SearchDoctorsAsync` removed from `IPatientService`/`PatientService`; now lives in `IDoctorService`/`DoctorService`
- `GET /api/patient/doctors` removed from `PatientController`

Remaining out-of-scope items (deferred):

- Filter by clinic location — not implemented (deferred)
- Pagination — not implemented (deferred)

### Phase 8 – Doctor Queue Management (Not Started)

| Task                                                                        | Status     |
| --------------------------------------------------------------------------- | ---------- |
| `GET /api/doctor/appointments/today` — today's queue ordered by queueNumber | ❌ Missing |
| `GET /api/doctor/appointments/future` — future appointments grouped by date | ❌ Missing |
| `PUT /api/appointments/{id}/status` — mark COMPLETED or NO-SHOW             | ❌ Missing |
| Status transition validation (no backwards transitions)                     | ❌ Missing |
| `lastActionLog` update on COMPLETED / NO-SHOW                               | ❌ Missing |

### Phase 9 – Ratings & Reviews (Not Started)

| Task                                                                                  | Status     |
| ------------------------------------------------------------------------------------- | ---------- |
| `ReviewDocument` entity / Firestore sub-collection `/doctors/{id}/reviews/{reviewId}` | ❌ Missing |
| Rating eligibility check (appointment must be COMPLETED)                              | ❌ Missing |
| `POST /api/appointments/{id}/rate` — create review                                    | ❌ Missing |
| `GET /api/doctors/{id}/reviews` — list reviews                                        | ❌ Missing |
| `PUT /api/reviews/{reviewId}` — patient edits own review                              | ❌ Missing |
| `ratingScore` + `totalRatings` aggregation on doctor document                         | ❌ Missing |

### Phase 10 – Polish (Not Started)

| Task                                                                                        | Status                                           |
| ------------------------------------------------------------------------------------------- | ------------------------------------------------ |
| Custom exception classes per error type                                                     | ❌ Missing                                       |
| Firestore composite indexes for common queries                                              | ❌ Missing                                       |
| Egypt timezone (EET/UTC+2) conversion in API responses                                      | ❌ Missing (all times currently returned as UTC) |
| Atomic Firestore transaction for concurrent booking prevention                              | ❌ Missing (currently uses plain `SetAsync`)     |
| Rollback Firebase user if Firestore creation fails (noted as TODO in AuthenticationService) | ❌ Missing                                       |
| Remove / gate `AuthTestController` for production                                           | ❌ Missing                                       |
| `Firebase:ApiKey` placeholder in `appsettings.json` needs real value                        | ⚠️ Config gap                                    |

### Other Gaps Observed

| Item                                                                                                                         | Notes                                                                                                                                                     |
| ---------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `ValidateCancellationEligibility` (2-hour window) exists in `AppointmentValidator` but is **never called**                   | The actual cancellation flow uses `ValidateCancellationRequest` which has no time restriction. The 2-hour method is dead code. Decide: remove or wire up. |
| `DeleteAppointmentAsync` in `AppointmentRepository` is implemented but never called                                          | Cancellation uses status update, not deletion. Safe to leave but worth noting.                                                                            |
| `GetUserRoleAsync` in `IUserRepository` / `UserRepository` is implemented but never called by any service                    | May be useful for Phase 5 public doctor lookup.                                                                                                           |
| Doctor search in `PatientService.SearchDoctorsAsync` does **not** enforce `acceptingAppointments=true` by default            | Caller must pass `accepting: true` explicitly. Phase 5 public search should default to `true`.                                                            |
| `AvailableSlotsResponse` / `GetAvailableSlotsAsync` implemented in `DoctorService` but **no controller endpoint** exposes it | Needs a route added (e.g., `GET /api/doctor/slots?date=...` or patient-facing).                                                                           |

---

## 5. Architecture Reference

```
backend/
├── Domain/                          ← Pure entities, enums, no dependencies
│   ├── Entities/
│   │   ├── User.cs                  ← Abstract base (Id, Email, Name, Phone, Role, CreatedAt, UpdatedAt)
│   │   ├── Patient.cs               ← + BloodType, DateOfBirth, MedicalHistory
│   │   ├── Doctor.cs                ← + Specialty, ClinicAddress, ConsultationFee, Schedule, RatingScore, TotalRatings, AcceptingAppointments
│   │   ├── Appointment.cs           ← Full appointment document model
│   │   ├── AppointmentAction.cs     ← Audit log entry (Timestamp, Action, PerformedBy)
│   │   ├── PatientDataSnapshot.cs   ← Immutable patient info at booking time
│   │   ├── ScheduleData.cs          ← Dictionary<string, ScheduleDayInfo> + DayNames[]
│   │   └── ScheduleDayInfo.cs       ← Open, StartTime, EndTime, Capacity
│   └── Enums/
│       ├── UserRole.cs              ← Patient=0, Doctor=1
│       └── AppointmentStatus.cs     ← PENDING=1, COMPLETED=2, NO_SHOW=3, CANCELLED=4
│
├── Application/                     ← Interfaces + DTOs + Utilities (no Firebase deps)
│   ├── Interfaces/
│   │   ├── IAuthenticationService.cs
│   │   ├── ITokenService.cs
│   │   ├── IUserRepository.cs
│   │   ├── IAppointmentRepository.cs
│   │   ├── IPatientService.cs
│   │   └── IDoctorService.cs
│   ├── DTOs/
│   │   ├── Requests.cs              ← All request records
│   │   └── Responses.cs             ← All response records
│   └── Utilities/
│       ├── AppointmentValidator.cs  ← Booking + cancellation + capacity validation
│       ├── QueueManager.cs          ← Queue number calculation
│       ├── ScheduleSlotCalculator.cs← Hourly slot generation for available slots
│       └── ScheduleValidator.cs     ← Full schedule structure validation
│
├── Infrastructure/                  ← Firebase + Firestore implementations
│   ├── Firebase/
│   │   ├── FirebaseAuthProvider.cs  ← CreateUser, VerifyToken, GetUser
│   │   └── FirebaseClaimsManager.cs ← SetCustomClaims, BuildPatientClaims, BuildDoctorClaims
│   ├── Services/
│   │   ├── AuthenticationService.cs ← Registration orchestration
│   │   ├── TokenService.cs          ← JWT extraction, Firebase REST login (test only)
│   │   ├── PatientService.cs        ← Patient CRUD + booking + search
│   │   └── DoctorService.cs         ← Doctor CRUD + schedule + capacity + slots + cancel
│   └── Repositories/
│       ├── UserRepository.cs        ← Firestore CRUD for /patients and /doctors
│       └── AppointmentRepository.cs ← Firestore CRUD for /appointments
│
└── API/                             ← ASP.NET Core controllers + middleware
    ├── Program.cs                   ← Firebase init, DI registration, middleware pipeline
    ├── appsettings.json             ← Firebase:CredentialsPath, ProjectId, ApiKey
    ├── Middleware/
    │   └── JwtAuthenticationMiddleware.cs
    └── Controllers/
        ├── AuthController.cs        ← POST /api/auth/register/patient|doctor
        ├── AuthTestController.cs    ← POST /api/auth/test/login|verify-token
        ├── PatientController.cs     ← GET|PUT /api/patient/profile, PUT /api/patient/medical-history,
        │                               POST /api/patient/appointments/book,
        │                               GET /api/patient/appointments/upcoming|history,
        │                               POST /api/patient/appointments/cancel
        ├── DoctorsController.cs    ← GET /api/doctors?specialty=, GET /api/doctors/{doctorId}
        └── DoctorController.cs     ← GET|PUT /api/doctor/profile, PUT /api/doctor/schedule,
                                        PUT /api/doctor/capacity, PUT /api/doctor/accepting-appointments,
                                        POST /api/doctor/appointments/cancel
```

---

## 6. Firebase / Firestore Configuration

| Setting                          | Value                                                                   |
| -------------------------------- | ----------------------------------------------------------------------- |
| Firebase Project ID              | `ai-health-vault`                                                       |
| Service Account Key Path         | `D:\health-app\serviceAccountKey.json`                                  |
| Firebase API Key                 | `YOUR_FIREBASE_API_KEY_HERE` ← **needs real value in appsettings.json** |
| Firestore Collections            | `/patients`, `/doctors`, `/appointments`                                |
| Reviews Sub-collection (Phase 9) | `/doctors/{doctorId}/reviews/{reviewId}`                                |

---

## 7. Custom Claims Reference

| Claim Key               | Patient      | Doctor              | Notes                                                   |
| ----------------------- | ------------ | ------------------- | ------------------------------------------------------- |
| `role`                  | `"patient"`  | `"doctor"`          | Maps to `ClaimTypes.Role` in middleware                 |
| `userId`                | Firebase UID | Firebase UID        | Extracted in controllers via `User.FindFirst("userId")` |
| `email`                 | user email   | user email          |                                                         |
| `bloodType`             | e.g. `"O+"`  | —                   |                                                         |
| `specialty`             | —            | e.g. `"Cardiology"` |                                                         |
| `acceptingAppointments` | —            | `true`/`false`      | Updated on toggle                                       |

---

_This document is the source of truth for Phase 5. All file paths are relative to `c:\Users\amrs5\OneDrive\Desktop\health-app\`._
