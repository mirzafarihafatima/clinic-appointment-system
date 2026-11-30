using Clinic.Application.Doctors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinic.Web.Pages.Doctors;

public class IndexModel(DoctorService doctors) : PageModel
{
    public IReadOnlyList<DoctorDto> Doctors { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct) =>
        Doctors = await doctors.GetAllAsync(ct: ct);

    public async Task<IActionResult> OnPostToggleAsync(int id, bool activate, CancellationToken ct)
    {
        var result = await doctors.SetActiveAsync(id, activate, ct);
        if (result.IsSuccess)
            TempData["Success"] = activate ? "Doctor is now accepting appointments." : "Doctor will no longer receive new appointments.";
        else
            TempData["Error"] = result.Error!.Message;

        return RedirectToPage();
    }
}
