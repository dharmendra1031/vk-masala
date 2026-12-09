using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VKMasale.Web.Controllers;

[Authorize(Roles="SuperAdmin")]
public sealed class AdminPreviewController : Controller
{
    public IActionResult Index() => View();
}
