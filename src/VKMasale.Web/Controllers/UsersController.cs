using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VKMasale.Data;
using VKMasale.Web.Models;

namespace VKMasale.Web.Controllers;

[Authorize(Policy="users.view")]
[Route("admin/users")]
public sealed class UsersController(UserStore store,IPasswordHasher<string> hasher,ILogger<UsersController> logger):Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search,CancellationToken ct)
    {
        if(search?.Length>150) return BadRequest();
        ViewData["Search"]=search;
        return View(await store.ListAsync(search,ct));
    }

    [Authorize(Roles="SuperAdmin"),HttpGet("create")]
    public IActionResult Create()=>View("Editor",new UserManagementInput());

    [Authorize(Roles="SuperAdmin"),HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id,CancellationToken ct)
    {
        var user=(await store.ListAsync(null,ct)).SingleOrDefault(x=>x.Id==id);
        return user is null ? NotFound() : View("Editor",new UserManagementInput
            {Id=user.Id,Username=user.Username,DisplayName=user.DisplayName});
    }

    [Authorize(Roles="SuperAdmin"),HttpPost("save"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(UserManagementInput model,CancellationToken ct)
    {
        if(model.Id<0) return BadRequest();
        if(model.Id==0 && string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password),"Password is required.");
        if(model.Id>0)
        {
            var user=(await store.ListAsync(null,ct)).SingleOrDefault(x=>x.Id==model.Id);
            if(user is null) return NotFound();
            model.Username=user.Username;
            ModelState.Remove(nameof(model.Username));
            ModelState.Remove(nameof(model.Password));
        }
        if(!ModelState.IsValid) return View("Editor",model);
        var result=await Write(model.Id==0?"create":"edit",model.Id,model.Username,model.DisplayName.Trim(),
            model.Id==0?hasher.HashPassword(model.Username,model.Password!):null,false,ct);
        if(result==UserWriteResult.Duplicate)
        {
            ModelState.AddModelError(nameof(model.Username),"Username already exists.");
            model.Password=null;
            ModelState.Remove(nameof(model.Password));
            return View("Editor",model);
        }
        return Finish(result);
    }

    [Authorize(Roles="SuperAdmin"),HttpPost("{id:int}/status"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id,bool active,CancellationToken ct)
    {
        if(!ModelState.IsValid) return BadRequest();
        return Finish(await Write("status",id,null,null,null,active,ct));
    }

    [Authorize(Roles="SuperAdmin"),HttpGet("{id:int}/reset")]
    public async Task<IActionResult> Reset(int id,CancellationToken ct)
    {
        if(id==ActorId) return Forbid();
        var user=(await store.ListAsync(null,ct)).SingleOrDefault(x=>x.Id==id);
        return user is null ? NotFound() : View(new UserManagementInput
            {Id=id,Username=user.Username,DisplayName=user.DisplayName});
    }

    [Authorize(Roles="SuperAdmin"),HttpPost("{id:int}/reset"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset(int id,string? password,CancellationToken ct)
    {
        if(id==ActorId) return Forbid();
        if(string.IsNullOrWhiteSpace(password)||password.Length is <12 or >128)
            return BadRequest("Password must be 12–128 characters.");
        return Finish(await Write("reset",id,null,null,hasher.HashPassword("user",password),false,ct));
    }

    private int ActorId=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private async Task<UserWriteResult> Write(string action,int id,string? username,string? name,string? hash,bool active,CancellationToken ct)
    {
        try
        {
            return await store.ManageAsync(ActorId,Guid.Parse(User.FindFirstValue("security_stamp")!),
                action,id,username,name,hash,active,ct);
        }
        catch(Exception ex) when(!ct.IsCancellationRequested)
        {
            logger.LogError(ex,"User management operation failed.");
            throw;
        }
    }
    private IActionResult Finish(UserWriteResult result)
    {
        if(result==UserWriteResult.Missing) return NotFound();
        if(result==UserWriteResult.Forbidden) return StatusCode(403,"Operation not allowed for this account.");
        if(result==UserWriteResult.LastAdmin) return Conflict("The last active Super Admin cannot be deactivated.");
        if(result!=UserWriteResult.Saved) return Conflict("User could not be saved.");
        TempData["Saved"]="User saved successfully.";
        return Redirect("/admin/users");
    }
}
