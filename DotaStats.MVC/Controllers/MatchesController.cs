using DotaStats.Application.Match;
using DotaStats.Application.Player;
using DotaStats.MVC.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DotaStats.MVC.Controllers;

[EnableRateLimiting(RequestProtection.DataPolicy)]
public class MatchesController(MatchDetailsService service) : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [AcceptVerbs("GET", "POST")]
    [ServiceFilter<DataRefreshFilter>]
    public async Task<IActionResult> Details(long id, string? steamId, CancellationToken cancellationToken,
        bool fromProfile = false)
    {
        ViewData["MatchId"] = id;
        if (SteamId.TryGetAccountId(steamId, out var accountId))
        {
            ViewData["SteamId"] = steamId;
            ViewData["AccountId"] = accountId;
            ViewData["FromProfile"] = fromProfile;
        }
        if (id <= 0)
        {
            Response.StatusCode = 400;
            ViewData["Error"] = "Podaj poprawny identyfikator meczu.";
            return View();
        }
        try
        {
            var match = await service.GetMatchDetails(id, cancellationToken);
            if (match is null)
            {
                Response.StatusCode = 404;
                ViewData["Error"] = "Nie znaleziono tego meczu w OpenDota.";
            }
            return View(match);
        }
        catch (MatchDataException exception)
        {
            Response.StatusCode = 503;
            ViewData["Error"] = exception.Message;
            return View();
        }
    }
}
