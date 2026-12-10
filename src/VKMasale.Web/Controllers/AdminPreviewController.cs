using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VKMasale.Data;

namespace VKMasale.Web.Controllers;

[Authorize]
public sealed class AdminPreviewController(UserStore users, AuditLogStore audit, ILogger<AdminPreviewController> logger) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        try
        {
            var counts = PermissionAccess.Can(User,"users.view") || PermissionAccess.Can(User,"roles.view")
                ? await users.ReadDashboardCountsAsync(PermissionAccess.Can(User,"users.view"),PermissionAccess.Can(User,"roles.view"),ct)
                : new DashboardCounts(null,null,null);
            var recent = User.IsInRole("SuperAdmin")
                ? (await audit.ReadAsync(null,null,null,null,ct)).Take(5).ToList()
                : new List<AuditEntry>();
            return View(new AdminDashboard(counts,recent));
        }
        catch(Exception ex) when(!ct.IsCancellationRequested)
        {
            logger.LogError(ex,"Dashboard data could not be loaded.");
            return StatusCode(503,"Dashboard is temporarily unavailable.");
        }
    }
}
public sealed record AdminDashboard(DashboardCounts Counts,List<AuditEntry> Recent);
