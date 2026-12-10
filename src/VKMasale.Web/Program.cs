using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using VKMasale.Data;
using VKMasale.Web;
using VKMasale.Web.Controllers;

var checkDatabase = args.Contains("--check-db", StringComparer.Ordinal);
var bootstrap = args.Contains("--bootstrap-admin", StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(args.Where(a => a != "--check-db" && a != "--bootstrap-admin").ToArray());
var connectionString = builder.Configuration.GetConnectionString("VKMasaleDb");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddSingleton(new SqlConnectionFactory(connectionString));
    builder.Services.AddScoped<CompanySettingsStore>();
    builder.Services.AddScoped<UserStore>();
    builder.Services.AddScoped<AuditLogStore>();
}

if (checkDatabase)
{
    try
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine("VKMasaleDb is not configured.");
            return 1;
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var connected = await new SqlConnectionFactory(connectionString).CheckAsync(timeout.Token);
        Console.WriteLine(connected ? "Database connection: PASS" : "Database connection: FAIL");
        return connected ? 0 : 1;
    }
    catch (Exception)
    {
        Console.Error.WriteLine("Database connection: FAIL. Check SQL Server and connection configuration.");
        return 1;
    }
}

var hasher = new PasswordHasher<string>();
if (bootstrap)
{
    var username=Environment.GetEnvironmentVariable("VK_BOOTSTRAP_USERNAME") ?? "";
    var password=Environment.GetEnvironmentVariable("VK_BOOTSTRAP_PASSWORD") ?? "";
    if(string.IsNullOrWhiteSpace(connectionString) ||
        !System.Text.RegularExpressions.Regex.IsMatch(username,@"\A[A-Za-z0-9._-]{3,80}\z") ||
        password.Length is <12 or >128 || string.IsNullOrWhiteSpace(password))
    {
        Console.Error.WriteLine("Valid database and bootstrap credentials are required.");
        return 1;
    }
    try
    {
        var created=await new UserStore(new SqlConnectionFactory(connectionString))
            .BootstrapAsync(username,hasher.HashPassword(username,password));
        Console.WriteLine(created ? "Initial administrator created." : "Bootstrap refused: users already exist.");
        return created ? 0 : 1;
    }
    catch
    {
        Console.Error.WriteLine("Bootstrap failed. Check database schema and configuration.");
        return 1;
    }
}

builder.Services.AddScoped<CompanyBranding>();
builder.Services.AddSingleton<IPasswordHasher<string>>(hasher);
builder.Services.AddSingleton(new LoginDummyHash(hasher.HashPassword("dummy",Guid.NewGuid().ToString())));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath="/admin/login";
    options.AccessDeniedPath="/admin/denied";
    options.Cookie.Name="VKMasale.Admin";
    options.Cookie.HttpOnly=true;
    options.Cookie.SameSite=SameSiteMode.Lax;
    options.Cookie.SecurePolicy=builder.Environment.IsDevelopment()?CookieSecurePolicy.SameAsRequest:CookieSecurePolicy.Always;
    options.ExpireTimeSpan=TimeSpan.FromMinutes(30);
    options.SlidingExpiration=false;
    options.Events.OnValidatePrincipal=async context =>
    {
        var valid=false;
        try
        {
            if(int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier),out var id) &&
                Guid.TryParse(context.Principal?.FindFirstValue("security_stamp"),out var stamp) &&
                context.HttpContext.RequestServices.GetService<UserStore>() is {} store)
            {
                valid=await store.IsSessionValidAsync(id,stamp,context.HttpContext.RequestAborted);
                if(valid && context.Principal?.Identity is ClaimsIdentity identity && !context.Principal.IsInRole("SuperAdmin"))
                {
                    foreach(var claim in identity.FindAll(PermissionAccess.ClaimType).ToArray()) identity.RemoveClaim(claim);
                    foreach(var code in await store.ReadPermissionsAsync(id,stamp,context.HttpContext.RequestAborted))
                        identity.AddClaim(new Claim(PermissionAccess.ClaimType,code));
                }
            }
        }
        catch(Exception ex) when(!context.HttpContext.RequestAborted.IsCancellationRequested)
        {
            valid=false;
            context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                .CreateLogger("SessionValidation").LogError(ex,"Session validation failed.");
        }
        if(!valid)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    };
});
builder.Services.AddAuthorization(options =>
{
    foreach(var code in PermissionAccess.Codes)
        options.AddPolicy(code,policy=>policy.RequireAuthenticatedUser().RequireAssertion(ctx=>PermissionAccess.Can(ctx.User,code)));
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode=429;
    options.AddPolicy("login",context=>RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",_=>new FixedWindowRateLimiterOptions
        { PermitLimit=30,Window=TimeSpan.FromMinutes(1),QueueLimit=0 }));
});
builder.Services.AddControllersWithViews(options => options.Filters.Add<AdminErrorFilter>());
var app = builder.Build();

// Admin routes require cookie authentication and the seeded SuperAdmin role.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/", () => Results.Text("VK Masale — development foundation"));
app.UseStaticFiles();
app.UseRouting();
app.Use(async (context,next) =>
{
    if(context.Request.Path.StartsWithSegments("/admin"))
        context.Response.Headers.CacheControl="no-store";
    await next();
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapControllerRoute("admin-settings", "admin/settings",
    new { controller = "Settings", action = "Index" });
app.MapControllerRoute("admin-layout-preview", "admin/preview",
    new { controller = "AdminPreview", action = "Index" });
await app.RunAsync();
return 0;
