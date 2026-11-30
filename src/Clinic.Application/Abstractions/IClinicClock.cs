namespace Clinic.Application.Abstractions;

/// <summary>
/// The current time in the clinic's local time zone.
/// Wrapped in an interface so business rules can be tested with a fixed time.
/// </summary>
public interface IClinicClock
{
    DateTime Now { get; }
    DateOnly Today => DateOnly.FromDateTime(Now);
}
