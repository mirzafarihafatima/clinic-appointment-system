using Clinic.Domain.Common;
using Clinic.Domain.Enums;

namespace Clinic.Domain.Entities;

public sealed class Appointment : Entity
{
    private Appointment() { } // Required by EF Core

    public int PatientId { get; private set; }
    public Patient Patient { get; private set; } = default!;

    public int DoctorId { get; private set; }
    public Doctor Doctor { get; private set; } = default!;

    /// <summary>Start time in clinic local time.</summary>
    public DateTime Start { get; private set; }

    /// <summary>End time in clinic local time.</summary>
    public DateTime End { get; private set; }

    public string Reason { get; private set; } = default!;
    public AppointmentStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Books a new appointment. Rules that need the database
    /// (double booking) are checked by the application layer.
    /// </summary>
    public static Appointment Book(Patient patient, Doctor doctor, DateTime start, string reason, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(patient);
        ArgumentNullException.ThrowIfNull(doctor);

        if (!doctor.IsActive)
            throw new DomainException($"{doctor.FullName} is not accepting appointments.");
        if (start <= now)
            throw new DomainException("Appointments must be booked for a future time.");
        if (!doctor.WorksOn(DateOnly.FromDateTime(start)))
            throw new DomainException($"{doctor.FullName} does not work on {start.DayOfWeek}s.");
        if (!doctor.IsValidSlotStart(start))
            throw new DomainException(
                $"Choose a slot between {doctor.DayStart:HH\\:mm} and {doctor.DayEnd:HH\\:mm} " +
                $"in {doctor.SlotMinutes}-minute steps.");

        return new Appointment
        {
            Patient = patient,
            PatientId = patient.Id,
            Doctor = doctor,
            DoctorId = doctor.Id,
            Start = start,
            End = start.AddMinutes(doctor.SlotMinutes),
            Reason = Guard.Required(reason, "Reason for visit", 500),
            Status = AppointmentStatus.Scheduled,
            CreatedAt = now
        };
    }

    public void Complete(string? notes, DateTime now)
    {
        EnsureScheduled("completed");
        if (now < Start)
            throw new DomainException("An appointment cannot be completed before it starts.");

        Notes = Guard.Optional(notes, "Notes", 2000);
        Status = AppointmentStatus.Completed;
    }

    public void Cancel(string reason, DateTime now)
    {
        EnsureScheduled("cancelled");
        if (now >= End)
            throw new DomainException("A past appointment cannot be cancelled. Mark it as completed or no-show instead.");

        CancellationReason = Guard.Required(reason, "Cancellation reason", 500);
        Status = AppointmentStatus.Cancelled;
    }

    public void MarkNoShow(DateTime now)
    {
        EnsureScheduled("marked as no-show");
        if (now < Start)
            throw new DomainException("A patient can only be marked as no-show after the appointment time.");

        Status = AppointmentStatus.NoShow;
    }

    public bool Overlaps(DateTime start, DateTime end) => Start < end && start < End;

    private void EnsureScheduled(string action)
    {
        if (Status != AppointmentStatus.Scheduled)
            throw new DomainException($"Only scheduled appointments can be {action}. This one is {Status}.");
    }
}
