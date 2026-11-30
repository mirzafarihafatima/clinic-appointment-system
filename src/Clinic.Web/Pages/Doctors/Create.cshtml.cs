using System.ComponentModel.DataAnnotations;
using Clinic.Application.Doctors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinic.Web.Pages.Doctors;

public class CreateModel(DoctorService doctors) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        var result = await doctors.CreateAsync(new CreateDoctorRequest(
            Input.FullName, Input.Specialization, Input.Phone, Input.Email,
            Input.DayStart, Input.DayEnd, Input.SlotMinutes, Input.WeeklyOffDay), ct);

        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error!.Message);
            return Page();
        }

        TempData["Success"] = $"{result.Value.FullName} added.";
        return RedirectToPage("Index");
    }

    public sealed class InputModel
    {
        [Required, StringLength(150), Display(Name = "Full name")]
        public string FullName { get; set; } = "Dr. ";

        [Required, StringLength(100)]
        public string Specialization { get; set; } = "";

        [Required, StringLength(20), Display(Name = "Phone number")]
        public string Phone { get; set; } = "";

        [EmailAddress, StringLength(200)]
        public string? Email { get; set; }

        [Display(Name = "Starts at")]
        public TimeOnly DayStart { get; set; } = new(9, 0);

        [Display(Name = "Ends at")]
        public TimeOnly DayEnd { get; set; } = new(17, 0);

        [Range(5, 240), Display(Name = "Slot length (minutes)")]
        public int SlotMinutes { get; set; } = 20;

        [Display(Name = "Weekly off day")]
        public DayOfWeek WeeklyOffDay { get; set; } = DayOfWeek.Sunday;
    }
}
