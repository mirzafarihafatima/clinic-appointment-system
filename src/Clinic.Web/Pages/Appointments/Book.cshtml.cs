using System.ComponentModel.DataAnnotations;
using Clinic.Application.Abstractions;
using Clinic.Application.Appointments;
using Clinic.Application.Doctors;
using Clinic.Application.Patients;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinic.Web.Pages.Appointments;

public class BookModel(
    AppointmentService appointments,
    PatientService patients,
    DoctorService doctors,
    IClinicClock clock) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<PatientDto> Patients { get; private set; } = [];
    public IReadOnlyList<DoctorDto> Doctors { get; private set; } = [];

    public async Task OnGetAsync(int? patientId, CancellationToken ct)
    {
        Input.PatientId = patientId;
        Input.Date = clock.Today;
        await LoadListsAsync(ct);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await appointments.BookAsync(
                new BookAppointmentRequest(Input.PatientId!.Value, Input.DoctorId!.Value, Input.Start!.Value, Input.Reason), ct);

            if (result.IsSuccess)
            {
                var a = result.Value;
                TempData["Success"] = $"Booked {a.PatientName} with {a.DoctorName} on {a.Start:ddd dd MMM} at {a.Start:HH:mm}.";
                return RedirectToPage("Index", new { date = DateOnly.FromDateTime(a.Start).ToString("yyyy-MM-dd") });
            }

            ModelState.AddModelError(string.Empty, result.Error!.Message);
        }

        await LoadListsAsync(ct);
        return Page();
    }

    private async Task LoadListsAsync(CancellationToken ct)
    {
        Patients = await patients.SearchAsync(null, ct);
        Doctors = await doctors.GetAllAsync(activeOnly: true, ct);
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Please select a patient.")]
        public int? PatientId { get; set; }

        [Required(ErrorMessage = "Please select a doctor.")]
        public int? DoctorId { get; set; }

        public DateOnly? Date { get; set; }

        [Required(ErrorMessage = "Please pick a time slot.")]
        public DateTime? Start { get; set; }

        [Required(ErrorMessage = "Please enter the reason for the visit."), StringLength(500)]
        public string Reason { get; set; } = "";
    }
}
