using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VKMasale.Web.Controllers;

[Authorize]
public sealed class AdminPreviewController : Controller
{
    public IActionResult Index() => View();
}
