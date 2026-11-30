using Clinic.Domain.Entities;
using Clinic.Domain.Enums;

namespace Clinic.Application.Abstractions;

// The Application layer defines WHAT it needs from storage.
// The Infrastructure layer decides HOW (EF Core + PostgreSQL).

public interface IPatientRepository
{
    Task<Patient?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Patient>> SearchAsync(string? searchTerm, CancellationToken ct = default);
    Task<bool> ExistsWithPhoneAsync(string phone, string firstName, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
    void Add(Patient patient);
}

public interface IDoctorRepository
{
    Task<Doctor?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Doctor>> GetAllAsync(bool activeOnly, CancellationToken ct = default);
    Task<int> CountActiveAsync(CancellationToken ct = default);
    void Add(Doctor doctor);
}

public interface IAppointmentRepository
{
    /// <summary>Loads the appointment together with its patient and doctor.</summary>
    Task<Appointment?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Appointment>> ListAsync(AppointmentFilter filter, CancellationToken ct = default);

    /// <summary>Scheduled appointments for a doctor that overlap the given time range.</summary>
    Task<bool> DoctorHasOverlapAsync(int doctorId, DateTime start, DateTime end, CancellationToken ct = default);

    /// <summary>Scheduled appointments for a patient that overlap the given time range.</summary>
    Task<bool> PatientHasOverlapAsync(int patientId, DateTime start, DateTime end, CancellationToken ct = default);

    void Add(Appointment appointment);
}

public sealed record AppointmentFilter(
    DateTime? From = null,
    DateTime? To = null,
    int? DoctorId = null,
    int? PatientId = null,
    AppointmentStatus? Status = null,
    int? Take = null);

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
