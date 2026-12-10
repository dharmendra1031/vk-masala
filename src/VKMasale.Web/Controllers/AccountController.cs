using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VKMasale.Data;
using VKMasale.Web.Models;

namespace VKMasale.Web.Controllers;

public sealed class AccountController(IServiceProvider services, IWebHostEnvironment environment,
    IPasswordHasher<string> hasher, LoginDummyHash dummy, ILogger<AccountController> logger) : Controller
{
    [AllowAnonymous,HttpGet("/admin/login")]
    public IActionResult Login() => User.Identity?.IsAuthenticated==true
        ? Redirect("/admin/preview") : View(new LoginInput());

    [AllowAnonymous,HttpPost("/admin/login"),ValidateAntiForgeryToken,EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginInput model,CancellationToken ct)
    {
        if(!environment.IsDevelopment() && !Request.IsHttps)
            return BadRequest("HTTPS is required.");
        if(!ModelState.IsValid) return View(model);
        if(services.GetService<UserStore>() is not {} store)
            return StatusCode(503,"Login is unavailable. Contact administrator.");
        try
        {
            var user=await store.LoginAsync(model.Username.Trim().ToUpperInvariant(),
                candidate => hasher.VerifyHashedPassword(candidate?.Username ?? "dummy",
                    candidate?.PasswordHash ?? dummy.Value,model.Password)!=PasswordVerificationResult.Failed,ct);
            if(user is not null)
            {
                var claims=new[] {
                    new Claim(ClaimTypes.NameIdentifier,user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                    new Claim(ClaimTypes.Name,user.DisplayName),
                    new Claim(ClaimTypes.Role,user.IsSuperAdmin?"SuperAdmin":"Staff"),
                    new Claim("security_stamp",user.SecurityStamp.ToString())
                };
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(new ClaimsIdentity(claims,CookieAuthenticationDefaults.AuthenticationScheme)));
                return Redirect("/admin/preview");
            }
            ModelState.AddModelError(string.Empty,"Invalid credentials or account temporarily unavailable.");
        }
        catch(Exception ex) when(!ct.IsCancellationRequested)
        {
            logger.LogError(ex,"Login failed.");
            ModelState.AddModelError(string.Empty,"Login is unavailable. Try again later.");
        }
        model.Password="";
        ModelState.Remove(nameof(model.Password));
        return View(model);
    }

    [Authorize,HttpGet("/admin/profile")]
    public async Task<IActionResult> Profile(CancellationToken ct)
    {
        if(services.GetService<UserStore>() is not {} store)
            return StatusCode(503,"Account information is unavailable.");
        var id=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user=(await store.ListAsync(null,ct,id)).SingleOrDefault();
        return user is null?NotFound():View("Profile",user);
    }

    [Authorize,HttpPost("/admin/profile/password"),ValidateAntiForgeryToken,EnableRateLimiting("login")]
    public async Task<IActionResult> ChangePassword(string? currentPassword,string? newPassword,string? confirmPassword,CancellationToken ct)
    {
        if(!environment.IsDevelopment() && !Request.IsHttps) return BadRequest("HTTPS is required.");
        if(string.IsNullOrWhiteSpace(currentPassword)||currentPassword.Length>128)
            ModelState.AddModelError("currentPassword","Enter your current password.");
        if(string.IsNullOrWhiteSpace(newPassword)||newPassword.Length is <12 or >128)
            ModelState.AddModelError("newPassword","Password must be 12–128 characters.");
        if(!string.Equals(newPassword,confirmPassword,StringComparison.Ordinal))
            ModelState.AddModelError("confirmPassword","Passwords do not match.");
        if(!string.IsNullOrEmpty(newPassword)&&string.Equals(currentPassword,newPassword,StringComparison.Ordinal))
            ModelState.AddModelError("newPassword","Choose a different password.");
        if(!ModelState.IsValid) return await Profile(ct);
        if(services.GetService<UserStore>() is not {} store)
            return StatusCode(503,"Password change is unavailable.");
        var id=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var stamp=Guid.Parse(User.FindFirstValue("security_stamp")!);
        var changed=await store.ChangeOwnPasswordAsync(id,stamp,
            hash=>hasher.VerifyHashedPassword("user",hash,currentPassword!)!=PasswordVerificationResult.Failed,
            hasher.HashPassword("user",newPassword!),ct);
        if(!changed)
        {
            ModelState.AddModelError("currentPassword","Current password is incorrect or the session has expired.");
            return await Profile(ct);
        }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["PasswordChanged"]="Password changed successfully. Sign in with your new password.";
        return Redirect("/admin/login");
    }

    [Authorize,HttpPost("/admin/logout"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        try
        {
            if(int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id) &&
                Guid.TryParse(User.FindFirstValue("security_stamp"),out var stamp) &&
                services.GetService<UserStore>() is {} store)
                await store.RevokeAsync(id,stamp,ct);
        }
        catch(Exception ex) when(!ct.IsCancellationRequested)
        {
            logger.LogError(ex,"Unable to revoke session.");
            return StatusCode(503,"Unable to sign out securely. Try again.");
        }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/admin/login");
    }

    [AllowAnonymous,HttpGet("/admin/denied")]
    public IActionResult Denied() => StatusCode(403,"Access denied.");
}

public sealed record LoginDummyHash(string Value);
