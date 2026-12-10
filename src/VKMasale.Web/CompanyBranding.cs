using System.Globalization;
using VKMasale.Data;

namespace VKMasale.Web;

public sealed record CompanyBrand(string Name,bool HasLogo)
{
    public string Initials => string.Concat(Name.Split(' ',StringSplitOptions.RemoveEmptyEntries)
        .Take(2).Select(word=>StringInfo.GetNextTextElement(word))).ToUpperInvariant();
}

// Request-scoped metadata only; no duplicate logo storage or persistent stale cache.
public sealed class CompanyBranding(IServiceProvider services,ILogger<CompanyBranding> logger)
{
    private Task<CompanyBrand>? current;
    public Task<CompanyBrand> ReadAsync(CancellationToken ct) => current ??= LoadAsync(ct);
    private async Task<CompanyBrand> LoadAsync(CancellationToken ct)
    {
        try
        {
            var store=services.GetService<CompanySettingsStore>();
            if(store is not null)
            {
                var brand=await store.ReadBrandingAsync(ct);
                return new CompanyBrand(brand.Name,brand.HasLogo);
            }
        }
        catch(Exception ex) when(!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex,"Company branding unavailable.");
        }
        return new CompanyBrand("VK Masale",false);
    }
}
