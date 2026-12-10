using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VKMasale.Data;

namespace VKMasale.Web.Controllers;

[AllowAnonymous]
[Route("branding")]
public sealed class BrandingController(IServiceProvider services,ILogger<BrandingController> logger) : Controller
{
    [HttpGet("logo")]
    public async Task<IActionResult> Logo(CancellationToken ct)
    {
        Response.Headers.CacheControl="no-store";
        Response.Headers["X-Content-Type-Options"]="nosniff";
        try
        {
            if(services.GetService<CompanySettingsStore>() is not { } store) return NotFound();
            var logo=await store.ReadLogoAsync(ct);
            if(logo.Bytes is null || logo.Type is not ("image/png" or "image/jpeg" or "image/webp")) return NotFound();
            return File(logo.Bytes,logo.Type);
        }
        catch(Exception ex) when(!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex,"Company logo unavailable.");
            return StatusCode(503);
        }
    }
}
