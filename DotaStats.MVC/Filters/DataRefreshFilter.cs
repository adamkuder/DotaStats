using DotaStats.Application.Synchronization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DotaStats.MVC.Filters;

public class DataRefreshFilter(DataRefreshContext refresh) : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        refresh.ForceRefresh = bool.TryParse(context.HttpContext.Request.Query["refresh"], out var requested) && requested;
        context.HttpContext.Response.Headers.CacheControl = "no-store";
    }
    public void OnActionExecuted(ActionExecutedContext context) { }
}
