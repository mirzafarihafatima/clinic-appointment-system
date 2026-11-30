using Clinic.Application.Abstractions;
using Clinic.Application.Appointments;
using Clinic.Domain.Enums;

namespace Clinic.Application.Dashboard;

public sealed record DashboardDto(
    int TotalPatients,
    int ActiveDoctors,
    int TodayTotal,
    int TodayScheduled,
    int TodayCompleted,
    int TodayCancelledOrNoShow,
    IReadOnlyList<AppointmentDto> Upcoming);

public sealed class DashboardService(
    IPatientRepository patients,
    IDoctorRepository doctors,
    IAppointmentRepository appointments,
    IClinicClock clock)
{
    public async Task<DashboardDto> GetAsync(CancellationToken ct = default)
    {
        var todayStart = clock.Today.ToDateTime(TimeOnly.MinValue);

        var today = await appointments.ListAsync(
            new AppointmentFilter(From: todayStart, To: todayStart.AddDays(1)), ct);

        var upcoming = await appointments.ListAsync(
            new AppointmentFilter(From: clock.Now, Status: AppointmentStatus.Scheduled, Take: 8), ct);

        return new DashboardDto(
            TotalPatients: await patients.CountAsync(ct),
            ActiveDoctors: await doctors.CountActiveAsync(ct),
            TodayTotal: today.Count,
            TodayScheduled: today.Count(a => a.Status == AppointmentStatus.Scheduled),
            TodayCompleted: today.Count(a => a.Status == AppointmentStatus.Completed),
            TodayCancelledOrNoShow: today.Count(a => a.Status is AppointmentStatus.Cancelled or AppointmentStatus.NoShow),
            Upcoming: upcoming.Select(AppointmentDto.From).ToList());
    }
}
