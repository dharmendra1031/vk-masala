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
    public async Task<IActionResult> Index(CancellationToken ct)=>
        View((await store.ListRolesAsync(ct)).Where(r=>r.IsInternal && r.Name!="SuperAdmin").ToList());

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
        return Redirect("/admin/permissions/"+id);
    }
}
