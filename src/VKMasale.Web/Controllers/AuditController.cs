using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VKMasale.Data;

namespace VKMasale.Web.Controllers;

[Authorize(Roles="SuperAdmin")]
[Route("admin/audit")]
public sealed class AuditController(AuditLogStore store):Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? module,string? outcome,int? actorId,long? beforeId,CancellationToken ct)
    {
        if(!ModelState.IsValid || module?.Length>80 ||
            (outcome is not null && outcome is not ("Success" or "Denied")) ||
            actorId is <=0 || beforeId is <=0) return BadRequest();
        var rows=await store.ReadAsync(module,outcome,actorId,beforeId,ct);
        ViewData["Module"]=module;
        ViewData["Outcome"]=outcome;
        ViewData["ActorId"]=actorId;
        ViewData["NextId"]=rows.Count>100?(long?)rows[99].Id:null;
        return View(rows.Take(100).ToList());
    }
}
