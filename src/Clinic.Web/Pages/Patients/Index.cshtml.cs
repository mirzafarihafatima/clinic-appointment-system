using Clinic.Application.Patients;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinic.Web.Pages.Patients;

public class IndexModel(PatientService patients) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    public IReadOnlyList<PatientDto> Patients { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct) =>
        Patients = await patients.SearchAsync(Search, ct);
}
