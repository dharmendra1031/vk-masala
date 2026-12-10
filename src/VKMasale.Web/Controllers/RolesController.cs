using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VKMasale.Data;

namespace VKMasale.Web.Controllers;

[Authorize(Policy="roles.view")]
[Route("admin/roles")]
public sealed class RolesController(UserStore store):Controller
{
    private int Actor=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private Guid Stamp=>Guid.Parse(User.FindFirstValue("security_stamp")!);

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search,string? type,CancellationToken ct)
    {
        if(search?.Length>80 || type is not (null or "" or "internal" or "external")) return BadRequest();
        ViewData["Search"]=search;
        ViewData["Type"]=type;
        var roles=await store.ListRolesAsync(ct);
        return View(roles.Where(r=>(type!="internal"||r.IsInternal)&&(type!="external"||!r.IsInternal)&&
            (string.IsNullOrWhiteSpace(search)||(r.Name=="SuperAdmin"?"Super Admin":r.Name).Contains(search.Trim(),StringComparison.OrdinalIgnoreCase))).ToList());
    }

    [Authorize(Roles="SuperAdmin"),HttpPost("save"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int id,string? name,CancellationToken ct)
    {
        name=name?.Trim();
        if(!ModelState.IsValid || id<0) return BadRequest();
        if(name is null || name.Length is <2 or >80 ||
            !System.Text.RegularExpressions.Regex.IsMatch(name,@"\A[A-Za-z][A-Za-z0-9 _-]*\z"))
            return await RoleFormError(id,name,"Enter a valid role name (2–80 characters, starting with a letter).",400,ct);
        var result=await store.WriteRoleAsync(Actor,Stamp,id,name,null,ct);
        if(result==RoleWriteResult.Duplicate)
            return await RoleFormError(id,name,"Role name already exists. Choose another name.",409,ct);
        return Finish(result,"/admin/roles",id==0?"Role created successfully.":"Role renamed successfully.");
    }

    [Authorize(Roles="SuperAdmin"),HttpGet("assign/{id:int}")]
    public async Task<IActionResult> Assign(int id,CancellationToken ct)
    {
        if(id==Actor) return Forbid();
        var assignment=await store.ReadAssignmentAsync(id,ct);
        return assignment is null?NotFound():View(assignment);
    }

    [Authorize(Roles="SuperAdmin"),HttpPost("assign/{id:int}"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id,int[]? roleIds,CancellationToken ct)
    {
        if(!ModelState.IsValid || (roleIds?.Length??0)>100) return BadRequest();
        return Finish(await store.WriteRoleAsync(Actor,Stamp,id,null,roleIds??[],ct),"/admin/users","User roles updated successfully. Activate inactive accounts from Actions when ready.");
    }

    private async Task<IActionResult> RoleFormError(int id,string? name,string message,int status,CancellationToken ct)
    {
        ViewData["RoleErrorId"]=id;
        ViewData["RoleErrorName"]=name is { Length: <=80 }?name:string.Empty;
        ViewData["RoleError"]=message;
        Response.StatusCode=status;
        return View("Index",await store.ListRolesAsync(ct));
    }

    private IActionResult Finish(RoleWriteResult result,string redirect,string message)
    {
        if(result==RoleWriteResult.Missing) return NotFound();
        if(result==RoleWriteResult.Forbidden) return StatusCode(403,"Operation not allowed.");
        if(result==RoleWriteResult.Duplicate) return Conflict("Role name already exists.");
        if(result==RoleWriteResult.InvalidRole) return BadRequest("Invalid or external role.");
        TempData["Saved"]=message;
        return LocalRedirect(AdminListNavigation.Resolve(Url,redirect,Request.Query["returnUrl"].ToString()));
    }
}
