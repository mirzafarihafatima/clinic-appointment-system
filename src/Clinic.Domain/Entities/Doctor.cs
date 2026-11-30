using Clinic.Domain.Common;

namespace Clinic.Domain.Entities;

public sealed class Doctor : Entity
{
    private Doctor() { } // Required by EF Core

    public string FullName { get; private set; } = default!;
    public string Specialization { get; private set; } = default!;
    public string Phone { get; private set; } = default!;
    public string? Email { get; private set; }

    /// <summary>Time the doctor starts seeing patients (clinic local time).</summary>
    public TimeOnly DayStart { get; private set; }

    /// <summary>Time the doctor stops seeing patients (clinic local time).</summary>
    public TimeOnly DayEnd { get; private set; }

    /// <summary>Length of one appointment slot in minutes.</summary>
    public int SlotMinutes { get; private set; }

    public DayOfWeek WeeklyOffDay { get; private set; }
    public bool IsActive { get; private set; }

    public static Doctor Create(
        string fullName,
        string specialization,
        string phone,
        string? email,
        TimeOnly dayStart,
        TimeOnly dayEnd,
        int slotMinutes,
        DayOfWeek weeklyOffDay = DayOfWeek.Sunday)
    {
        var doctor = new Doctor
        {
            FullName = Guard.Required(fullName, "Doctor name", 150),
            Specialization = Guard.Required(specialization, "Specialization", 100),
            Phone = Guard.Phone(phone),
            Email = Guard.Email(email),
            IsActive = true
        };

        doctor.SetSchedule(dayStart, dayEnd, slotMinutes, weeklyOffDay);
        return doctor;
    }

    public void SetSchedule(TimeOnly dayStart, TimeOnly dayEnd, int slotMinutes, DayOfWeek weeklyOffDay)
    {
        if (slotMinutes is < 5 or > 240)
            throw new DomainException("Slot length must be between 5 and 240 minutes.");
        if (dayEnd <= dayStart)
            throw new DomainException("Working day must end after it starts.");
        if ((dayEnd - dayStart).TotalMinutes < slotMinutes)
            throw new DomainException("Working hours must fit at least one appointment slot.");
        if (!Enum.IsDefined(weeklyOffDay))
            throw new DomainException("Weekly off day is not valid.");

        DayStart = dayStart;
        DayEnd = dayEnd;
        SlotMinutes = slotMinutes;
        WeeklyOffDay = weeklyOffDay;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;

    public bool WorksOn(DateOnly date) => date.DayOfWeek != WeeklyOffDay;

    /// <summary>
    /// True when the doctor works on that day, the time falls inside working hours
    /// and the start lines up with the slot grid (e.g. 09:00, 09:20, 09:40...).
    /// </summary>
    public bool IsValidSlotStart(DateTime start)
    {
        var date = DateOnly.FromDateTime(start);
        if (!WorksOn(date))
            return false;

        var dayStart = date.ToDateTime(DayStart);
        var dayEnd = date.ToDateTime(DayEnd);
        if (start < dayStart || start.AddMinutes(SlotMinutes) > dayEnd)
            return false;

        var slotLength = TimeSpan.FromMinutes(SlotMinutes);
        return (start - dayStart).Ticks % slotLength.Ticks == 0;
    }

    /// <summary>All slot start times for a day, ignoring existing bookings.</summary>
    public IEnumerable<DateTime> GenerateSlots(DateOnly date)
    {
        if (!WorksOn(date))
            yield break;

        var dayStart = date.ToDateTime(DayStart);
        var workingMinutes = (int)(DayEnd - DayStart).TotalMinutes;

        for (var offset = 0; offset + SlotMinutes <= workingMinutes; offset += SlotMinutes)
        {
            yield return dayStart.AddMinutes(offset);
        }
    }
}
