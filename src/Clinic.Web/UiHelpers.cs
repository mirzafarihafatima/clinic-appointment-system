using Clinic.Domain.Enums;

namespace Clinic.Web;

public static class UiHelpers
{
    public static string StatusBadge(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Scheduled => "text-bg-primary",
        AppointmentStatus.Completed => "text-bg-success",
        AppointmentStatus.Cancelled => "text-bg-secondary",
        AppointmentStatus.NoShow => "text-bg-warning",
        _ => "text-bg-light"
    };

    public static string StatusText(AppointmentStatus status) =>
        status == AppointmentStatus.NoShow ? "No-show" : status.ToString();
}
