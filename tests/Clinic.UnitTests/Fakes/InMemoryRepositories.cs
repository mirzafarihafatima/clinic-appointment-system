using Clinic.Application.Abstractions;
using Clinic.Domain.Common;
using Clinic.Domain.Entities;
using Clinic.Domain.Enums;

namespace Clinic.UnitTests.Fakes;

/// <summary>
/// Simple in-memory stand-ins for the database, so application services
/// can be tested quickly without PostgreSQL.
/// </summary>
internal sealed class FakeDatabase : IUnitOfWork
{
    private int _nextId = 1000;

    public List<Patient> Patients { get; } = [];
    public List<Doctor> Doctors { get; } = [];
    public List<Appointment> Appointments { get; } = [];
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var entity in Patients.Cast<Entity>().Concat(Doctors).Concat(Appointments).Where(e => e.Id == 0))
            TestData.WithId(entity, _nextId++);

        SaveCount++;
        return Task.FromResult(1);
    }
}

internal sealed class FakeClock(DateTime now) : IClinicClock
{
    public DateTime Now { get; set; } = now;
}

internal sealed class FakePatientRepository(FakeDatabase db) : IPatientRepository
{
    public Task<Patient?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(db.Patients.FirstOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<Patient>> SearchAsync(string? searchTerm, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Patient>>(db.Patients
            .Where(p => string.IsNullOrWhiteSpace(searchTerm) || p.FullName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
            .ToList());

    public Task<bool> ExistsWithPhoneAsync(string phone, string firstName, CancellationToken ct = default) =>
        Task.FromResult(db.Patients.Any(p => p.Phone == phone && p.FirstName.Equals(firstName, StringComparison.OrdinalIgnoreCase)));

    public Task<int> CountAsync(CancellationToken ct = default) => Task.FromResult(db.Patients.Count);

    public void Add(Patient patient) => db.Patients.Add(patient);
}

internal sealed class FakeDoctorRepository(FakeDatabase db) : IDoctorRepository
{
    public Task<Doctor?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(db.Doctors.FirstOrDefault(d => d.Id == id));

    public Task<IReadOnlyList<Doctor>> GetAllAsync(bool activeOnly, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Doctor>>(db.Doctors.Where(d => !activeOnly || d.IsActive).ToList());

    public Task<int> CountActiveAsync(CancellationToken ct = default) => Task.FromResult(db.Doctors.Count(d => d.IsActive));

    public void Add(Doctor doctor) => db.Doctors.Add(doctor);
}

internal sealed class FakeAppointmentRepository(FakeDatabase db) : IAppointmentRepository
{
    public Task<Appointment?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(db.Appointments.FirstOrDefault(a => a.Id == id));

    public Task<IReadOnlyList<Appointment>> ListAsync(AppointmentFilter filter, CancellationToken ct = default)
    {
        IEnumerable<Appointment> query = db.Appointments;
        if (filter.From is { } from) query = query.Where(a => a.Start >= from);
        if (filter.To is { } to) query = query.Where(a => a.Start < to);
        if (filter.DoctorId is { } doctorId) query = query.Where(a => a.DoctorId == doctorId);
        if (filter.PatientId is { } patientId) query = query.Where(a => a.PatientId == patientId);
        if (filter.Status is { } status) query = query.Where(a => a.Status == status);
        query = query.OrderBy(a => a.Start);
        if (filter.Take is { } take) query = query.Take(take);
        return Task.FromResult<IReadOnlyList<Appointment>>(query.ToList());
    }

    public Task<bool> DoctorHasOverlapAsync(int doctorId, DateTime start, DateTime end, CancellationToken ct = default) =>
        Task.FromResult(db.Appointments.Any(a =>
            a.DoctorId == doctorId && a.Status == AppointmentStatus.Scheduled && a.Overlaps(start, end)));

    public Task<bool> PatientHasOverlapAsync(int patientId, DateTime start, DateTime end, CancellationToken ct = default) =>
        Task.FromResult(db.Appointments.Any(a =>
            a.PatientId == patientId && a.Status == AppointmentStatus.Scheduled && a.Overlaps(start, end)));

    public void Add(Appointment appointment) => db.Appointments.Add(appointment);
}
