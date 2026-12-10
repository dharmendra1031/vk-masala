using System.Security.Claims;

namespace VKMasale.Web;

public static class PermissionAccess
{
    public const string ClaimType="vk_permission";
    public static readonly string[] Codes=["settings.view","settings.edit","users.view","roles.view"];
    public static bool Can(ClaimsPrincipal user,string code) =>
        user.Identity?.IsAuthenticated==true &&
        (user.IsInRole("SuperAdmin") || user.HasClaim(ClaimType,code));
}
