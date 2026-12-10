using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VKMasale.Data;

namespace VKMasale.Web.Controllers;

[Authorize(Roles="SuperAdmin")]
[Route("admin/audit")]
public sealed class AuditController(AuditLogStore store):Controller
{
    // Audit storage is UTC. Date filters use the Indian business calendar (UTC+05:30).
    private static bool TryDate(string? value,out DateOnly? date)
    {
        date=null;
        if(string.IsNullOrWhiteSpace(value)) return true;
        if(!DateOnly.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var parsed)
            || parsed==DateOnly.MinValue || parsed==DateOnly.MaxValue) return false;
        date=parsed;
        return true;
    }
    private static DateTime UtcStart(DateOnly day) =>
        new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue),TimeSpan.FromMinutes(330)).UtcDateTime;

    [HttpGet("")]
    public async Task<IActionResult> Index(string? module,string? outcome,int? actorId,long? beforeId,
        string? username,string? fromDate,string? toDate,int pageSize=100,CancellationToken ct=default)
    {
        if(!ModelState.IsValid || module?.Length>80 || username?.Length>150 ||
            (outcome is not null && outcome is not ("Success" or "Denied")) ||
            actorId is <=0 || beforeId is <=0 || pageSize is not (10 or 25 or 50 or 100))
            return BadRequest("Invalid audit filters.");
        if(!TryDate(fromDate,out var from)||!TryDate(toDate,out var to)||
            (from.HasValue && to.HasValue && from.Value>to.Value))
            return BadRequest("Enter a valid date range. From date must not exceed To date.");
        username=string.IsNullOrWhiteSpace(username)?null:username.Trim();
        var rows=await store.ReadAsync(module,outcome,actorId,beforeId,ct,username,
            from.HasValue?UtcStart(from.Value):null,to.HasValue?UtcStart(to.Value.AddDays(1)):null,pageSize+1);
        var modules=await store.ReadModulesAsync(ct);
        if(module is not null && !modules.Contains(module)) modules.Add(module);
        ViewData["Modules"]=modules;
        ViewData["Module"]=module;
        ViewData["Outcome"]=outcome;
        ViewData["ActorId"]=actorId;
        ViewData["Username"]=username;
        ViewData["FromDate"]=fromDate;
        ViewData["ToDate"]=toDate;
        ViewData["PageSize"]=pageSize;
        ViewData["BeforeId"]=beforeId;
        ViewData["NextId"]=rows.Count>pageSize?(long?)rows[pageSize-1].Id:null;
        return View(rows.Take(pageSize).ToList());
    }
}
