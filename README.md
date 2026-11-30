# CareDesk — Clinic Appointment System

A clinic appointment booking system built with **ASP.NET Core 9**, **Clean Architecture** and **PostgreSQL**.
Front-desk staff can register patients, manage doctors' working hours, book appointments into free time slots,
and track each visit through to completion. It ships with a web UI (Razor Pages) **and** a REST API (Swagger).

> All names, phone numbers and records in this project are fictional demo data.

![Dashboard](docs/screenshots/dashboard.png)

## Features

- **Patients** — register, search by name / phone / MR number, update contact details, view full visit history
- **Doctors** — specialization, working hours, slot length and weekly off day; activate or deactivate
- **Smart booking** — shows only the free slots for the chosen doctor and date
- **Business rules enforced in the domain**
  - no double booking of a doctor, and a patient can't be in two appointments at once
  - bookings only inside the doctor's working hours, on the slot grid, on working days, in the future
  - appointment lifecycle: `Scheduled → Completed / Cancelled / No-show`, with guards (e.g. can't complete a visit before it starts, cancellation needs a reason)
  - a filtered unique index in PostgreSQL as a final safety net against two people booking the same slot at the same moment
- **Dashboard** — today's numbers and the next upcoming appointments
- **REST API** with Swagger UI and proper HTTP responses (`400` validation, `404` not found, `409` conflict as RFC 7807 Problem Details)
- **40 unit tests** for business rules and use cases (xUnit), running in milliseconds without a database
- Clinic time zone setting (e.g. `Asia/Karachi`) so the app behaves correctly on a cloud server running in UTC

## Screenshots

| Appointments for the day | Booking with live free slots |
|---|---|
| ![Appointments](docs/screenshots/appointments.png) | ![Book](docs/screenshots/book-appointment.png) |

| Patient record and history | Doctors and schedules |
|---|---|
| ![Patient](docs/screenshots/patient-details.png) | ![Doctors](docs/screenshots/doctors.png) |

## Architecture

The solution follows **Clean Architecture**: dependencies point inwards, so business rules don't depend on the database or the UI.

```mermaid
flowchart LR
    Web["Clinic.Web<br/>Razor Pages + REST API"] --> App["Clinic.Application<br/>Use cases, DTOs, interfaces"]
    Infra["Clinic.Infrastructure<br/>EF Core + PostgreSQL"] --> App
    App --> Domain["Clinic.Domain<br/>Entities + business rules"]
    Web -. "wires up (DI)" .-> Infra
```

| Project | Responsibility | Depends on |
|---|---|---|
| `Clinic.Domain` | Entities (`Patient`, `Doctor`, `Appointment`) with their rules. No frameworks. | nothing |
| `Clinic.Application` | Use cases (`AppointmentService`, `PatientService`...), DTOs, `Result` type, repository interfaces | Domain |
| `Clinic.Infrastructure` | EF Core `DbContext`, entity configurations, repositories, demo data, clinic clock | Application |
| `Clinic.Web` | Razor Pages UI, minimal-API endpoints, Swagger, dependency injection | Application, Infrastructure |
| `Clinic.UnitTests` | Domain and use-case tests with in-memory fakes | Application |

**Design choices**

- **Rich domain model.** Entities have private setters and factory methods (`Appointment.Book(...)`, `appointment.Cancel(...)`), so an invalid appointment can't be created anywhere in the code.
- **Result pattern.** Expected failures (bad input, not found, conflicts) come back as `Result<T>` values instead of exceptions, and the API maps them to the right status code in one place.
- **Repository interfaces in Application.** Use cases can be unit-tested with simple fakes, and the database can change without touching business code.
- **Testable time.** All "now" checks go through `IClinicClock`, so tests run at a fixed date and time.

## Tech stack

C# · .NET 9 · ASP.NET Core Razor Pages · Minimal APIs · Entity Framework Core 9 · PostgreSQL (Npgsql) · xUnit · Swagger (Swashbuckle) · Bootstrap 5 · Docker Compose

## Getting started

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download) or newer (Visual Studio 2022 17.12+ works)
- PostgreSQL 14+ — either local, or via Docker using the included `docker-compose.yml`

### 1. Start PostgreSQL

With Docker:

```bash
docker compose up -d
```

Or use your own PostgreSQL server and change the connection string in `src/Clinic.Web/appsettings.json`:

```json
"ConnectionStrings": {
  "ClinicDb": "Host=localhost;Port=5432;Database=clinic_db;Username=postgres;Password=postgres"
}
```

### 2. Run the app

```bash
dotnet run --project src/Clinic.Web
```

Or open `ClinicAppointmentSystem.sln` in Visual Studio, set **Clinic.Web** as the startup project and press **F5**.

On first run the app creates the database and fills it with demo doctors, patients and two weeks of appointments.
Turn this off with `"Clinic": { "SeedDemoData": false }`.

- Web UI: http://localhost:5180
- Swagger: http://localhost:5180/swagger

### 3. Run the tests

```bash
dotnet test
```

### Database migrations (optional)

The app creates the schema automatically. To manage schema changes with EF Core migrations instead:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project src/Clinic.Infrastructure --startup-project src/Clinic.Web --output-dir Persistence/Migrations
```

Once a migration exists, the app applies migrations on startup instead of creating the schema directly.
(If you switch an existing database over, drop it first so the migration can create it from scratch.)

## API overview

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/dashboard` | Today's summary and upcoming appointments |
| GET | `/api/patients?search=` | Search patients |
| POST | `/api/patients` | Register a patient |
| PUT | `/api/patients/{id}/contact` | Update phone / email |
| GET | `/api/patients/{id}/appointments` | Patient's appointment history |
| GET | `/api/doctors` | List doctors |
| POST | `/api/doctors` | Add a doctor |
| GET | `/api/doctors/{id}/slots?date=2026-12-01` | Free slots for a doctor on a date |
| GET | `/api/appointments?date=&doctorId=&status=` | List appointments |
| POST | `/api/appointments` | Book an appointment |
| POST | `/api/appointments/{id}/complete` | Complete with visit notes |
| POST | `/api/appointments/{id}/cancel` | Cancel with a reason |
| POST | `/api/appointments/{id}/no-show` | Mark as no-show |

Example: booking a slot that's already taken returns `409 Conflict`:

```json
{
  "title": "Conflict",
  "status": 409,
  "detail": "Dr. Bilal Ahmed already has an appointment at 02 Dec 2026 09:00."
}
```

## Possible next steps

- Authentication and roles (receptionist, doctor, admin) with ASP.NET Core Identity
- SMS / WhatsApp appointment reminders
- Integration tests against a real PostgreSQL instance (Testcontainers)
- HL7 FHIR `Appointment` / `Patient` resources for interoperability

## Author

**Fariha Fatima** — .NET developer (C#, VB.NET, ASP.NET Core, Oracle, PostgreSQL) with hands-on experience building hospital software.

## License

[MIT](LICENSE)
