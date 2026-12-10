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
    public async Task<IActionResult> Index(string? search,string? status,int? roleId,int pageNumber=1,int pageSize=25,CancellationToken ct=default)
    {
        if(!ModelState.IsValid || search?.Length>150 || status is not (null or "" or "active" or "inactive") ||
            roleId is <=0 || pageNumber is <1 or >1000000 || pageSize is not (10 or 25 or 50)) return BadRequest();
        var roles=(await store.ListRolesAsync(ct)).Where(r=>r.IsInternal).ToList();
        if(roleId.HasValue && !roles.Any(r=>r.Id==roleId.Value)) return BadRequest("Invalid internal role.");
        bool? active=status=="active"?true:status=="inactive"?false:null;
        var result=await store.PageAsync(search,active,roleId,pageNumber,pageSize,ct);
        var last=Math.Max(1L,(result.Total+pageSize-1)/pageSize);
        if(pageNumber>last) return RedirectToAction(nameof(Index),new {search,status,roleId,pageNumber=last,pageSize});
        return View(new UserListModel(result.Items,result.Total,roles,search,status,roleId,pageNumber,pageSize));
    }

    [Authorize(Roles="SuperAdmin"),HttpGet("create")]
    public IActionResult Create()=>View("Editor",new UserManagementInput());

    [Authorize(Roles="SuperAdmin"),HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id,CancellationToken ct)
    {
        var user=(await store.ListAsync(null,ct,id)).SingleOrDefault();
        return user is null ? NotFound() : View("Editor",new UserManagementInput
            {Id=user.Id,Username=user.Username,DisplayName=user.DisplayName});
    }

    [Authorize(Roles="SuperAdmin"),HttpPost("save"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(UserManagementInput model,CancellationToken ct)
    {
        if(model.Id<0) return BadRequest();
        if(model.Id==0 && string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password),"Password is required.");
        if(model.Id==0 && !string.Equals(model.Password,model.ConfirmPassword,StringComparison.Ordinal))
            ModelState.AddModelError(nameof(model.ConfirmPassword),"Passwords do not match.");
        if(model.Id>0)
        {
            var user=(await store.ListAsync(null,ct,model.Id)).SingleOrDefault();
            if(user is null) return NotFound();
            model.Username=user.Username;
            ModelState.Remove(nameof(model.Username));
            ModelState.Remove(nameof(model.Password));
            ModelState.Remove(nameof(model.ConfirmPassword));
        }
        if(!ModelState.IsValid) return View("Editor",model);
        var result=await Write(model.Id==0?"create":"edit",model.Id,model.Username,model.DisplayName.Trim(),
            model.Id==0?hasher.HashPassword(model.Username,model.Password!):null,false,ct);
        if(result==UserWriteResult.Duplicate)
        {
            ModelState.AddModelError(nameof(model.Username),"Username already exists.");
            model.Password=null;
            model.ConfirmPassword=null;
            ModelState.Remove(nameof(model.Password));
            return View("Editor",model);
        }
        return Finish(result,model.Id==0?"User created. Assign roles and activate the account from Actions.":"User details updated successfully.");
    }

    [Authorize(Roles="SuperAdmin"),HttpPost("{id:int}/status"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id,bool active,CancellationToken ct)
    {
        if(!ModelState.IsValid) return BadRequest();
        return Finish(await Write("status",id,null,null,null,active,ct),active?"User activated successfully.":"User deactivated successfully.");
    }

    [Authorize(Roles="SuperAdmin"),HttpGet("{id:int}/reset")]
    public async Task<IActionResult> Reset(int id,CancellationToken ct)
    {
        if(id==ActorId) return Forbid();
        var user=(await store.ListAsync(null,ct,id)).SingleOrDefault();
        return user is null ? NotFound() : View(new UserManagementInput
            {Id=id,Username=user.Username,DisplayName=user.DisplayName});
    }

    [Authorize(Roles="SuperAdmin"),HttpPost("{id:int}/reset"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset(int id,string? password,string? confirmPassword,CancellationToken ct)
    {
        if(id==ActorId) return Forbid();
        if(string.IsNullOrWhiteSpace(password)||password.Length is <12 or >128)
            ModelState.AddModelError("password","Password must be 12–128 characters.");
        if(!string.Equals(password,confirmPassword,StringComparison.Ordinal))
            ModelState.AddModelError("confirmPassword","Passwords do not match.");
        if(!ModelState.IsValid)
        {
            var user=(await store.ListAsync(null,ct,id)).SingleOrDefault();
            if(user is null) return NotFound();
            Response.StatusCode=400;
            return View(new UserManagementInput{Id=id,Username=user.Username,DisplayName=user.DisplayName});
        }
        return Finish(await Write("reset",id,null,null,hasher.HashPassword("user",password!),false,ct),"Password reset successfully. Existing session revoked.");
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
    private IActionResult Finish(UserWriteResult result,string message)
    {
        if(result==UserWriteResult.Missing) return NotFound();
        if(result==UserWriteResult.Forbidden) return StatusCode(403,"Operation not allowed for this account.");
        if(result==UserWriteResult.LastAdmin) return Conflict("The last active Super Admin cannot be deactivated.");
        if(result!=UserWriteResult.Saved) return Conflict("User could not be saved.");
        TempData["Saved"]=message;
        return LocalRedirect(AdminListNavigation.Resolve(Url,"/admin/users",Request.Query["returnUrl"].ToString()));
    }
}
