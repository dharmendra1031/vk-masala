using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VKMasale.Data;

namespace VKMasale.Web.Controllers;

[Authorize(Roles="SuperAdmin")]
[Route("admin/permissions")]
public sealed class PermissionsController(UserStore store):Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search,CancellationToken ct)
    {
        if(search?.Length>80) return BadRequest();
        ViewData["Search"]=search;
        return View((await store.ListRolesAsync(ct,true)).Where(r=>r.IsInternal && r.Name!="SuperAdmin" &&
            (string.IsNullOrWhiteSpace(search)||r.Name.Contains(search.Trim(),StringComparison.OrdinalIgnoreCase))).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Edit(int id,CancellationToken ct)
    {
        var model=await store.ReadRolePermissionsAsync(id,ct);
        return model is null?NotFound():View(model);
    }

    [HttpPost("{id:int}"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int id,int[]? permissionIds,CancellationToken ct)
    {
        if(!ModelState.IsValid || (permissionIds?.Length??0)>1000) return BadRequest();
        var result=await store.SaveRolePermissionsAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            Guid.Parse(User.FindFirstValue("security_stamp")!),id,permissionIds??[],ct);
        if(result==RoleWriteResult.Forbidden) return StatusCode(403);
        if(result!=RoleWriteResult.Saved) return BadRequest("Invalid role or permission. Settings edit requires view.");
        TempData["Saved"]="Permissions saved successfully.";
        var returnUrl=AdminListNavigation.Resolve(Url,"/admin/permissions",Request.Query["returnUrl"].ToString());
        return LocalRedirect(AdminListNavigation.Link("/admin/permissions/"+id,"/admin/permissions",returnUrl));
    }
}
