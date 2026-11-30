using Clinic.Application.Abstractions;
using Clinic.Application.Dashboard;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Clinic.Web.Pages;

public class IndexModel(DashboardService dashboard, IClinicClock clock) : PageModel
{
    public DashboardDto Data { get; private set; } = default!;
    public DateTime Now { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        Now = clock.Now;
        Data = await dashboard.GetAsync(ct);
    }
}
