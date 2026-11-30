using Clinic.Application.Abstractions;
using Clinic.Application.Common;
using Clinic.Domain.Common;
using Clinic.Domain.Entities;
using Clinic.Domain.Enums;

namespace Clinic.Application.Appointments;

public sealed class AppointmentService(
    IAppointmentRepository appointments,
    IPatientRepository patients,
    IDoctorRepository doctors,
    IUnitOfWork unitOfWork,
    IClinicClock clock)
{
    public async Task<IReadOnlyList<AppointmentDto>> ListAsync(
        DateOnly? date = null,
        int? doctorId = null,
        int? patientId = null,
        AppointmentStatus? status = null,
        CancellationToken ct = default)
    {
        var from = date?.ToDateTime(TimeOnly.MinValue);
        var filter = new AppointmentFilter(from, from?.AddDays(1), doctorId, patientId, status);

        var list = await appointments.ListAsync(filter, ct);
        return list.Select(AppointmentDto.From).ToList();
    }

    public async Task<Result<AppointmentDto>> GetAsync(int id, CancellationToken ct = default)
    {
        var appointment = await appointments.GetByIdAsync(id, ct);
        return appointment is null
            ? Error.NotFound($"Appointment {id} was not found.")
            : AppointmentDto.From(appointment);
    }

    public async Task<Result<AppointmentDto>> BookAsync(BookAppointmentRequest request, CancellationToken ct = default)
    {
        var patient = await patients.GetByIdAsync(request.PatientId, ct);
        if (patient is null)
            return Error.NotFound($"Patient {request.PatientId} was not found.");

        var doctor = await doctors.GetByIdAsync(request.DoctorId, ct);
        if (doctor is null)
            return Error.NotFound($"Doctor {request.DoctorId} was not found.");

        Appointment appointment;
        try
        {
            appointment = Appointment.Book(patient, doctor, request.Start, request.Reason, clock.Now);
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        // Rules that need to look at other appointments live here, not in the entity.
        if (await appointments.DoctorHasOverlapAsync(doctor.Id, appointment.Start, appointment.End, ct))
            return Error.Conflict($"{doctor.FullName} already has an appointment at {appointment.Start:dd MMM yyyy HH:mm}.");

        if (await appointments.PatientHasOverlapAsync(patient.Id, appointment.Start, appointment.End, ct))
            return Error.Conflict($"{patient.FullName} already has another appointment at that time.");

        appointments.Add(appointment);
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DuplicateRecordException)
        {
            // Someone else took the slot between our check and our save.
            return Error.Conflict("That slot was just booked by someone else. Please pick another time.");
        }

        return AppointmentDto.From(appointment);
    }

    public Task<Result<AppointmentDto>> CancelAsync(int id, CancelAppointmentRequest request, CancellationToken ct = default) =>
        ChangeStatusAsync(id, a => a.Cancel(request.Reason, clock.Now), ct);

    public Task<Result<AppointmentDto>> CompleteAsync(int id, CompleteAppointmentRequest request, CancellationToken ct = default) =>
        ChangeStatusAsync(id, a => a.Complete(request.Notes, clock.Now), ct);

    public Task<Result<AppointmentDto>> MarkNoShowAsync(int id, CancellationToken ct = default) =>
        ChangeStatusAsync(id, a => a.MarkNoShow(clock.Now), ct);

    private async Task<Result<AppointmentDto>> ChangeStatusAsync(int id, Action<Appointment> change, CancellationToken ct)
    {
        var appointment = await appointments.GetByIdAsync(id, ct);
        if (appointment is null)
            return Error.NotFound($"Appointment {id} was not found.");

        try
        {
            change(appointment);
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return AppointmentDto.From(appointment);
    }
}
