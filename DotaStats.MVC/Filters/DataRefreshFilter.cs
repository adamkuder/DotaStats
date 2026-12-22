using DotaStats.Application.Synchronization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DotaStats.MVC.Filters;

public sealed class DataRefreshFilter(DataRefreshContext refresh) : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        refresh.ForceRefresh = HttpMethods.IsPost(context.HttpContext.Request.Method);
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
