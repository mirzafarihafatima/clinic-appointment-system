using Clinic.Application.Appointments;
using Clinic.Application.Dashboard;
using Clinic.Application.Doctors;
using Clinic.Application.Patients;
using Clinic.Domain.Enums;

namespace Clinic.Web.Endpoints;

/// <summary>
/// REST API. Each endpoint is a thin wrapper: it calls one use case and maps the result to HTTP.
/// </summary>
internal static class ClinicApi
{
    public static void MapClinicApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        // ---------- Patients ----------
        var patients = api.MapGroup("/patients").WithTags("Patients");

        patients.MapGet("/", async (string? search, PatientService service, CancellationToken ct) =>
            Results.Ok(await service.SearchAsync(search, ct)));

        patients.MapGet("/{id:int}", async (int id, PatientService service, CancellationToken ct) =>
            (await service.GetAsync(id, ct)).ToHttp());

        patients.MapPost("/", async (RegisterPatientRequest request, PatientService service, CancellationToken ct) =>
            (await service.RegisterAsync(request, ct)).ToHttp(p => Results.Created($"/api/patients/{p.Id}", p)));

        patients.MapPut("/{id:int}/contact", async (int id, UpdatePatientContactRequest request, PatientService service, CancellationToken ct) =>
            (await service.UpdateContactAsync(id, request, ct)).ToHttp());

        patients.MapGet("/{id:int}/appointments", async (int id, AppointmentService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(patientId: id, ct: ct)));

        // ---------- Doctors ----------
        var doctors = api.MapGroup("/doctors").WithTags("Doctors");

        doctors.MapGet("/", async (bool? activeOnly, DoctorService service, CancellationToken ct) =>
            Results.Ok(await service.GetAllAsync(activeOnly ?? false, ct)));

        doctors.MapGet("/{id:int}", async (int id, DoctorService service, CancellationToken ct) =>
            (await service.GetAsync(id, ct)).ToHttp());

        doctors.MapPost("/", async (CreateDoctorRequest request, DoctorService service, CancellationToken ct) =>
            (await service.CreateAsync(request, ct)).ToHttp(d => Results.Created($"/api/doctors/{d.Id}", d)));

        doctors.MapPost("/{id:int}/activate", async (int id, DoctorService service, CancellationToken ct) =>
            (await service.SetActiveAsync(id, true, ct)).ToHttp());

        doctors.MapPost("/{id:int}/deactivate", async (int id, DoctorService service, CancellationToken ct) =>
            (await service.SetActiveAsync(id, false, ct)).ToHttp());

        doctors.MapGet("/{id:int}/slots", async (int id, DateOnly date, DoctorService service, CancellationToken ct) =>
            (await service.GetAvailableSlotsAsync(id, date, ct)).ToHttp())
            .WithSummary("Free appointment slots for a doctor on a given date (yyyy-MM-dd).");

        // ---------- Appointments ----------
        var appointments = api.MapGroup("/appointments").WithTags("Appointments");

        appointments.MapGet("/", async (DateOnly? date, int? doctorId, int? patientId, AppointmentStatus? status,
                AppointmentService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(date, doctorId, patientId, status, ct)));

        appointments.MapGet("/{id:int}", async (int id, AppointmentService service, CancellationToken ct) =>
            (await service.GetAsync(id, ct)).ToHttp());

        appointments.MapPost("/", async (BookAppointmentRequest request, AppointmentService service, CancellationToken ct) =>
            (await service.BookAsync(request, ct)).ToHttp(a => Results.Created($"/api/appointments/{a.Id}", a)));

        appointments.MapPost("/{id:int}/cancel", async (int id, CancelAppointmentRequest request, AppointmentService service, CancellationToken ct) =>
            (await service.CancelAsync(id, request, ct)).ToHttp());

        appointments.MapPost("/{id:int}/complete", async (int id, CompleteAppointmentRequest request, AppointmentService service, CancellationToken ct) =>
            (await service.CompleteAsync(id, request, ct)).ToHttp());

        appointments.MapPost("/{id:int}/no-show", async (int id, AppointmentService service, CancellationToken ct) =>
            (await service.MarkNoShowAsync(id, ct)).ToHttp());

        // ---------- Dashboard ----------
        api.MapGet("/dashboard", async (DashboardService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(ct))).WithTags("Dashboard");
    }
}
