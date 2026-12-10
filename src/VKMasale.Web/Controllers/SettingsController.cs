using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using VKMasale.Core;
using VKMasale.Data;

namespace VKMasale.Web.Controllers;

[Authorize(Policy="settings.view")]
public sealed class SettingsController( IServiceProvider services, ILogger<SettingsController> logger) : Controller
{
    private CompanySettingsStore? Store => services.GetService<CompanySettingsStore>();

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        if (Store is not { } store) return StatusCode(503,"Database is not configured.");
        try
        {
            var saved = await store.ReadAsync(ct);
            SetLogo(saved.Logo,saved.LogoType);
            return View(saved.Settings);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex,"Unable to load settings.");
            return StatusCode(503,"Settings are unavailable. Check database setup.");
        }
    }

    [Authorize(Policy="settings.edit")]
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(2_097_152)]
    public async Task<IActionResult> Index(CompanySettings model, IFormFile? logoFile, bool removeLogo, CancellationToken ct)
    {
        if (Store is not { } store) return StatusCode(503,"Database is not configured.");
        byte[]? bytes = null;
        string? type = null;
        if (logoFile is { Length: > 0 })
        {
            if (removeLogo) ModelState.AddModelError("logoFile","Choose either upload or remove, not both.");
            else if (logoFile.Length > 1_048_576) ModelState.AddModelError("logoFile","Logo must be 1 MB or smaller.");
            else
            {
                using var stream = new MemoryStream();
                await logoFile.CopyToAsync(stream,ct);
                bytes = stream.ToArray();
                if (bytes.Length >= 8 && bytes.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10})) type = "image/png";
                else if (bytes.Length >= 4 && bytes[0]==255 && bytes[1]==216 && bytes[2]==255 && bytes[^2]==255 && bytes[^1]==217) type = "image/jpeg";
                else if(IsWebP(bytes)) type = "image/webp";
                else ModelState.AddModelError("logoFile","Upload a PNG, JPEG or WebP image.");
            }
        }
        try
        {
            if (!ModelState.IsValid)
            {
                var saved = await store.ReadAsync(ct);
                SetLogo(saved.Logo,saved.LogoType);
                return View(model);
            }
            await store.SaveAsync(model,bytes,type,removeLogo,int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),ct);
            TempData["Saved"] = "Settings saved successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex,"Unable to save settings.");
            ModelState.AddModelError(string.Empty,"Unable to save settings. Check database setup and try again.");
            return View(model);
        }
    }

    private static bool IsWebP(byte[] bytes)
    {
        if(bytes.Length<20 || !bytes.AsSpan(0,4).SequenceEqual("RIFF"u8) ||
           !bytes.AsSpan(8,4).SequenceEqual("WEBP"u8)) return false;
        var declared=System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(4,4));
        if((long)declared+8!=bytes.Length) return false;
        var chunk=bytes.AsSpan(12,4);
        var size=System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(16,4));
        return size>0 && (long)size+20+(size%2)<=bytes.Length &&
            (chunk.SequenceEqual("VP8 "u8)||chunk.SequenceEqual("VP8L"u8)||chunk.SequenceEqual("VP8X"u8));
    }

    private void SetLogo(byte[]? bytes, string? type)
    {
        if (bytes is not null && type is ("image/png" or "image/jpeg" or "image/webp"))
            ViewData["Logo"] = "/branding/logo";
    }
}
