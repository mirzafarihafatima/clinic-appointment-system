using Clinic.Domain.Entities;
using Clinic.Domain.Enums;

namespace Clinic.Application.Appointments;

public sealed record AppointmentDto(
    int Id,
    int PatientId,
    string PatientName,
    string MedicalRecordNumber,
    int DoctorId,
    string DoctorName,
    string Specialization,
    DateTime Start,
    DateTime End,
    string Reason,
    AppointmentStatus Status,
    string? Notes,
    string? CancellationReason)
{
    public static AppointmentDto From(Appointment a) => new(
        a.Id,
        a.PatientId, a.Patient.FullName, a.Patient.MedicalRecordNumber,
        a.DoctorId, a.Doctor.FullName, a.Doctor.Specialization,
        a.Start, a.End, a.Reason, a.Status, a.Notes, a.CancellationReason);
}

public sealed record BookAppointmentRequest(int PatientId, int DoctorId, DateTime Start, string Reason);

public sealed record CancelAppointmentRequest(string Reason);

public sealed record CompleteAppointmentRequest(string? Notes);
