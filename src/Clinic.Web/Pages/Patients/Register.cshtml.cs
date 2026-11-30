using System.ComponentModel.DataAnnotations;
using Clinic.Application.Patients;
using Clinic.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinic.Web.Pages.Patients;

public class RegisterModel(PatientService patients) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        var result = await patients.RegisterAsync(new RegisterPatientRequest(
            Input.FirstName, Input.LastName, Input.DateOfBirth!.Value, Input.Gender!.Value, Input.Phone, Input.Email), ct);

        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error!.Message);
            return Page();
        }

        TempData["Success"] = $"{result.Value.FullName} registered as {result.Value.MedicalRecordNumber}.";
        return RedirectToPage("Details", new { id = result.Value.Id });
    }

    public sealed class InputModel
    {
        [Required, StringLength(100), Display(Name = "First name")]
        public string FirstName { get; set; } = "";

        [Required, StringLength(100), Display(Name = "Last name")]
        public string LastName { get; set; } = "";

        [Required, Display(Name = "Date of birth")]
        public DateOnly? DateOfBirth { get; set; }

        [Required]
        public Gender? Gender { get; set; }

        [Required, StringLength(20), Display(Name = "Phone number")]
        public string Phone { get; set; } = "";

        [EmailAddress, StringLength(200)]
        public string? Email { get; set; }
    }
}
