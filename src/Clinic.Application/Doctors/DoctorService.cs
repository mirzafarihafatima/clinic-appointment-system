using Clinic.Application.Abstractions;
using Clinic.Application.Common;
using Clinic.Domain.Common;
using Clinic.Domain.Entities;
using Clinic.Domain.Enums;

namespace Clinic.Application.Doctors;

public sealed class DoctorService(
    IDoctorRepository doctors,
    IAppointmentRepository appointments,
    IUnitOfWork unitOfWork,
    IClinicClock clock)
{
    public async Task<IReadOnlyList<DoctorDto>> GetAllAsync(bool activeOnly = false, CancellationToken ct = default)
    {
        var list = await doctors.GetAllAsync(activeOnly, ct);
        return list.Select(DoctorDto.From).ToList();
    }

    public async Task<Result<DoctorDto>> GetAsync(int id, CancellationToken ct = default)
    {
        var doctor = await doctors.GetByIdAsync(id, ct);
        return doctor is null
            ? Error.NotFound($"Doctor {id} was not found.")
            : DoctorDto.From(doctor);
    }

    public async Task<Result<DoctorDto>> CreateAsync(CreateDoctorRequest request, CancellationToken ct = default)
    {
        Doctor doctor;
        try
        {
            doctor = Doctor.Create(
                request.FullName, request.Specialization, request.Phone, request.Email,
                request.DayStart, request.DayEnd, request.SlotMinutes, request.WeeklyOffDay);
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        doctors.Add(doctor);
        await unitOfWork.SaveChangesAsync(ct);
        return DoctorDto.From(doctor);
    }

    public async Task<Result> SetActiveAsync(int id, bool isActive, CancellationToken ct = default)
    {
        var doctor = await doctors.GetByIdAsync(id, ct);
        if (doctor is null)
            return Result.Failure(Error.NotFound($"Doctor {id} was not found."));

        if (isActive) doctor.Activate();
        else doctor.Deactivate();

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    /// <summary>
    /// Free slots for a doctor on a given day: the doctor's slot grid,
    /// minus slots in the past, minus slots already booked.
    /// </summary>
    public async Task<Result<IReadOnlyList<TimeSlotDto>>> GetAvailableSlotsAsync(int doctorId, DateOnly date, CancellationToken ct = default)
    {
        var doctor = await doctors.GetByIdAsync(doctorId, ct);
        if (doctor is null)
            return Error.NotFound($"Doctor {doctorId} was not found.");

        if (!doctor.IsActive || !doctor.WorksOn(date))
            return Result<IReadOnlyList<TimeSlotDto>>.Success([]);

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var booked = await appointments.ListAsync(
            new AppointmentFilter(From: dayStart, To: dayStart.AddDays(1), DoctorId: doctorId, Status: AppointmentStatus.Scheduled),
            ct);

        var now = clock.Now;
        IReadOnlyList<TimeSlotDto> free = doctor.GenerateSlots(date)
            .Select(start => new TimeSlotDto(start, start.AddMinutes(doctor.SlotMinutes)))
            .Where(slot => slot.Start > now)
            .Where(slot => !booked.Any(a => a.Overlaps(slot.Start, slot.End)))
            .ToList();

        return Result<IReadOnlyList<TimeSlotDto>>.Success(free);
    }
}
