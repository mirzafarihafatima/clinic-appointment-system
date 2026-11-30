using System.ComponentModel.DataAnnotations;
using Clinic.Application.Appointments;
using Clinic.Application.Patients;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinic.Web.Pages.Patients;

public class DetailsModel(PatientService patients, AppointmentService appointments) : PageModel
{
    public PatientDto Patient { get; private set; } = default!;
    public IReadOnlyList<AppointmentDto> Appointments { get; private set; } = [];

    [BindProperty]
    public ContactInput Contact { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        if (!await LoadAsync(id, ct))
            return NotFound();

        Contact = new ContactInput { Phone = Patient.Phone, Email = Patient.Email };
        return Page();
    }

    public async Task<IActionResult> OnPostContactAsync(int id, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await patients.UpdateContactAsync(id, new UpdatePatientContactRequest(Contact.Phone, Contact.Email), ct);
            if (result.IsSuccess)
            {
                TempData["Success"] = "Contact details updated.";
                return RedirectToPage(new { id });
            }

            ModelState.AddModelError(string.Empty, result.Error!.Message);
        }

        return await LoadAsync(id, ct) ? Page() : NotFound();
    }

    private async Task<bool> LoadAsync(int id, CancellationToken ct)
    {
        var result = await patients.GetAsync(id, ct);
        if (result.IsFailure)
            return false;

        Patient = result.Value;
        Appointments = (await appointments.ListAsync(patientId: id, ct: ct))
            .OrderByDescending(a => a.Start)
            .ToList();
        return true;
    }

    public sealed class ContactInput
    {
        [Required, StringLength(20), Display(Name = "Phone number")]
        public string Phone { get; set; } = "";

        [EmailAddress, StringLength(200)]
        public string? Email { get; set; }
    }
}
