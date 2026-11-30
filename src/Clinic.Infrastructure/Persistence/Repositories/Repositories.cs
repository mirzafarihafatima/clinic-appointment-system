using Clinic.Application.Abstractions;
using Clinic.Domain.Entities;
using Clinic.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Persistence.Repositories;

internal sealed class PatientRepository(ClinicDbContext db) : IPatientRepository
{
    public Task<Patient?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Patients.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Patient>> SearchAsync(string? searchTerm, CancellationToken ct = default)
    {
        var query = db.Patients.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();

            // "MR-000012" or "12" searches by record number.
            var idText = term.StartsWith("MR-", StringComparison.OrdinalIgnoreCase) ? term[3..] : term;
            var hasId = int.TryParse(idText, out var id);

            var pattern = $"%{term}%";
            query = query.Where(p =>
                (hasId && p.Id == id) ||
                EF.Functions.ILike(p.FirstName, pattern) ||
                EF.Functions.ILike(p.LastName, pattern) ||
                EF.Functions.ILike(p.FirstName + " " + p.LastName, pattern) ||
                p.Phone.Contains(term));
        }

        return await query
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
            .Take(200)
            .ToListAsync(ct);
    }

    public Task<bool> ExistsWithPhoneAsync(string phone, string firstName, CancellationToken ct = default) =>
        db.Patients.AnyAsync(p => p.Phone == phone && p.FirstName.ToLower() == firstName.ToLower(), ct);

    public Task<int> CountAsync(CancellationToken ct = default) => db.Patients.CountAsync(ct);

    public void Add(Patient patient) => db.Patients.Add(patient);
}

internal sealed class DoctorRepository(ClinicDbContext db) : IDoctorRepository
{
    public Task<Doctor?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Doctors.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<Doctor>> GetAllAsync(bool activeOnly, CancellationToken ct = default) =>
        await db.Doctors.AsNoTracking()
            .Where(d => !activeOnly || d.IsActive)
            .OrderBy(d => d.FullName)
            .ToListAsync(ct);

    public Task<int> CountActiveAsync(CancellationToken ct = default) =>
        db.Doctors.CountAsync(d => d.IsActive, ct);

    public void Add(Doctor doctor) => db.Doctors.Add(doctor);
}

internal sealed class AppointmentRepository(ClinicDbContext db) : IAppointmentRepository
{
    public Task<Appointment?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Appointment>> ListAsync(AppointmentFilter filter, CancellationToken ct = default)
    {
        var query = db.Appointments.AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .AsQueryable();

        if (filter.From is { } from) query = query.Where(a => a.Start >= from);
        if (filter.To is { } to) query = query.Where(a => a.Start < to);
        if (filter.DoctorId is { } doctorId) query = query.Where(a => a.DoctorId == doctorId);
        if (filter.PatientId is { } patientId) query = query.Where(a => a.PatientId == patientId);
        if (filter.Status is { } status) query = query.Where(a => a.Status == status);

        query = query.OrderBy(a => a.Start).ThenBy(a => a.Doctor.FullName);
        if (filter.Take is { } take) query = query.Take(take);

        return await query.ToListAsync(ct);
    }

    public Task<bool> DoctorHasOverlapAsync(int doctorId, DateTime start, DateTime end, CancellationToken ct = default) =>
        db.Appointments.AnyAsync(a =>
            a.DoctorId == doctorId &&
            a.Status == AppointmentStatus.Scheduled &&
            a.Start < end && start < a.End, ct);

    public Task<bool> PatientHasOverlapAsync(int patientId, DateTime start, DateTime end, CancellationToken ct = default) =>
        db.Appointments.AnyAsync(a =>
            a.PatientId == patientId &&
            a.Status == AppointmentStatus.Scheduled &&
            a.Start < end && start < a.End, ct);

    public void Add(Appointment appointment) => db.Appointments.Add(appointment);
}
