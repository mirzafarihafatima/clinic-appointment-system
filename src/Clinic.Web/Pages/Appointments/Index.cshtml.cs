using Clinic.Application.Abstractions;
using Clinic.Application.Appointments;
using Clinic.Application.Common;
using Clinic.Application.Doctors;
using Clinic.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinic.Web.Pages.Appointments;

public class IndexModel(AppointmentService appointments, DoctorService doctors, IClinicClock clock) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public DateOnly? Date { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? DoctorId { get; set; }

    [BindProperty(SupportsGet = true)]
    public AppointmentStatus? Status { get; set; }

    public IReadOnlyList<AppointmentDto> Appointments { get; private set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; private set; } = [];
    public DateTime Now { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        Date ??= clock.Today;
        Now = clock.Now;
        Doctors = await doctors.GetAllAsync(ct: ct);
        Appointments = await appointments.ListAsync(Date, DoctorId, status: Status, ct: ct);
    }

    public async Task<IActionResult> OnPostCompleteAsync(int id, string? notes, CancellationToken ct) =>
        Done(await appointments.CompleteAsync(id, new CompleteAppointmentRequest(notes), ct), "Appointment marked as completed.");

    public async Task<IActionResult> OnPostNoShowAsync(int id, CancellationToken ct) =>
        Done(await appointments.MarkNoShowAsync(id, ct), "Appointment marked as no-show.");

    public async Task<IActionResult> OnPostCancelAsync(int id, string reason, CancellationToken ct) =>
        Done(await appointments.CancelAsync(id, new CancelAppointmentRequest(reason), ct), "Appointment cancelled.");

    private RedirectToPageResult Done(Result<AppointmentDto> result, string successMessage)
    {
        if (result.IsSuccess)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = result.Error!.Message;

        // Keep the user's filters after the action.
        return RedirectToPage(new { date = Date?.ToString("yyyy-MM-dd"), doctorId = DoctorId, status = Status });
    }
}
