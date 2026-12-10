using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace VKMasale.Web;

public static class AdminListNavigation
{
    public static string Resolve(IUrlHelper url,string listPath,string? value) =>
        value is { Length: <=2048 } && (value==listPath || value.StartsWith(listPath+"?",StringComparison.Ordinal)) &&
        !value.Any(char.IsControl) && !value.Contains('#') && url.IsLocalUrl(value) ? value : listPath;

    public static string Link(string target,string listPath,string returnUrl) =>
        returnUrl==listPath ? target : QueryHelpers.AddQueryString(target,"returnUrl",returnUrl);
}
