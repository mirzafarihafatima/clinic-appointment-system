using Clinic.Application.Abstractions;

namespace Clinic.Infrastructure.Time;

/// <summary>
/// Returns the current time in the clinic's time zone (e.g. "Asia/Karachi"),
/// so the app behaves the same whether it runs on a local PC or a cloud server in UTC.
/// </summary>
internal sealed class ClinicClock : IClinicClock
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public ClinicClock(TimeProvider timeProvider, string? timeZoneId)
    {
        _timeProvider = timeProvider;
        _timeZone = string.IsNullOrWhiteSpace(timeZoneId)
            ? TimeZoneInfo.Local
            : TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    }

    public DateTime Now =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _timeZone).DateTime, DateTimeKind.Unspecified);
}
