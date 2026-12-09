using Microsoft.AspNetCore.Mvc;

namespace VKMasale.Web.Controllers;

public sealed class AdminPreviewController(IWebHostEnvironment environment) : Controller
{
    public IActionResult Index() => environment.IsDevelopment() ? View() : NotFound();
}
