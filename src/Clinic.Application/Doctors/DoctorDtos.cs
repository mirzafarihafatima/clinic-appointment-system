using Clinic.Domain.Entities;

namespace Clinic.Application.Doctors;

public sealed record DoctorDto(
    int Id,
    string FullName,
    string Specialization,
    string Phone,
    string? Email,
    TimeOnly DayStart,
    TimeOnly DayEnd,
    int SlotMinutes,
    DayOfWeek WeeklyOffDay,
    bool IsActive)
{
    public static DoctorDto From(Doctor d) => new(
        d.Id, d.FullName, d.Specialization, d.Phone, d.Email,
        d.DayStart, d.DayEnd, d.SlotMinutes, d.WeeklyOffDay, d.IsActive);
}

public sealed record CreateDoctorRequest(
    string FullName,
    string Specialization,
    string Phone,
    string? Email,
    TimeOnly DayStart,
    TimeOnly DayEnd,
    int SlotMinutes,
    DayOfWeek WeeklyOffDay = DayOfWeek.Sunday);

public sealed record TimeSlotDto(DateTime Start, DateTime End);
