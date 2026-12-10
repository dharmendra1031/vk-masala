using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VKMasale.Web;

public sealed class AdminErrorFilter : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        var request = context.HttpContext.Request;
        if (!request.Path.StartsWithSegments("/admin") ||
            !request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase)) return;
        int? status = context.Result switch
        {
            ObjectResult result => result.StatusCode,
            StatusCodeResult result => result.StatusCode,
            ContentResult result => result.StatusCode,
            _ => null
        };
        if (status is not (400 or 403 or 404 or 405 or 409 or 429 or 500 or 503)) return;
        string? detail = status < 500 && context.Result is ObjectResult { Value: string message } ? message : null;
        var text = detail ?? (status switch
        {
            400 => "Check the information and try again.",
            403 => "You do not have permission to perform this action.",
            404 => "The requested record or page could not be found.",
            405 => "This action is not available.",
            409 => "The operation conflicts with existing information.",
            429 => "Too many requests. Try again later.",
            _ => "The service is temporarily unavailable. Try again later."
        });
        var data = new ViewDataDictionary(new EmptyModelMetadataProvider(), context.ModelState)
        {
            Model = new AdminErrorModel(status.Value, text, context.HttpContext.User.Identity?.IsAuthenticated == true)
        };
        context.Result = new ViewResult { ViewName = "~/Views/Shared/AdminError.cshtml", ViewData = data, StatusCode = status };
    }
    public void OnResultExecuted(ResultExecutedContext context) { }
}

public sealed record AdminErrorModel(int Status, string Message, bool SignedIn);
