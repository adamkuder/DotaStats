using DotaStats.Application.Match;
using DotaStats.Application.Player;
using DotaStats.Application.Services;
using DotaStats.MVC.Filters;
using DotaStats.MVC.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DotaStats.MVC.Controllers;

[EnableRateLimiting(RequestProtection.DataPolicy)]
public class PlayersController(IPlayerService playerService, IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public IActionResult Index(string? steamId)
    {
        if (steamId is null)
            return View();

        steamId = steamId.Trim();
        if (!SteamId.TryGetAccountId(steamId, out _))
            return InvalidSteamId(steamId);

        return RedirectToAction(nameof(Details), new { steamId });
    }

    [AcceptVerbs("GET", "POST")]
    [ServiceFilter<DataRefreshFilter>]
    public async Task<IActionResult> Details(string? steamId, CancellationToken cancellationToken)
    {
        steamId = steamId?.Trim();
        if (string.IsNullOrEmpty(steamId))
            return RedirectToAction(nameof(Index));
        if (!SteamId.TryGetAccountId(steamId, out _))
            return InvalidSteamId(steamId);

        ViewData["SteamId"] = steamId;
        try
        {
            var player = await playerService.GetBySteamId(steamId, cancellationToken);
            if (player is not null)
                return View(player);

            ModelState.AddModelError(nameof(steamId), "OpenDota nie udostępnia profilu dla podanego SteamID.");
        }
        catch (PlayerSyncException exception)
        {
            ModelState.AddModelError(nameof(steamId), exception.Message);
        }
        return View(nameof(Index));
    }

    [HttpPost]
    [ServiceFilter<DataRefreshFilter>]
    public async Task<IActionResult> RefreshMatches([FromForm] string? steamId,
        [FromServices] RecentMatchService matchService, CancellationToken cancellationToken)
    {
        steamId = steamId?.Trim();
        if (steamId is null || !SteamId.TryGetAccountId(steamId, out _))
            return InvalidSteamId(steamId);

        try
        {
            var matches = await matchService.GetRecentMatches(steamId, cancellationToken);
            TempData[$"MatchRefreshStatus:{steamId}"] = matches.Count > 0
                ? "Zaktualizowano ostatnie mecze z OpenDota."
                : "OpenDota nie udostępnia ostatnich meczów tego gracza.";
        }
        catch (MatchDataException exception)
        {
            TempData[$"MatchRefreshError:{steamId}"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), null, new { steamId }, "local-matches");
    }

    [AcceptVerbs("GET", "POST")]
    [ServiceFilter<DataRefreshFilter>]
    public async Task<IActionResult> RecentMatches(string? steamId,
        [FromServices] RecentMatchService matchService, CancellationToken cancellationToken)
    {
        steamId = steamId?.Trim();
        if (steamId is null || !SteamId.TryGetAccountId(steamId, out _))
            return InvalidSteamId(steamId);

        ViewData["SteamId"] = steamId;
        try
        {
            return View(await matchService.GetRecentMatches(steamId, cancellationToken));
        }
        catch (MatchDataException exception)
        {
            ViewData["Error"] = exception.Message;
            return View(new List<RecentMatchDto>());
        }
    }

    [HttpGet]
    public IActionResult Create() => environment.IsDevelopment() ? View() : NotFound();

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] CreatePlayerInput input, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
            return NotFound();
        if (!ModelState.IsValid)
            return View(input);

        if (!await playerService.TryCreate(input.AccountId, input.PersonaName, input.AvatarUrl, cancellationToken))
        {
            ModelState.AddModelError(nameof(input.AccountId), "Gracz z tym identyfikatorem już istnieje.");
            return View(input);
        }

        return RedirectToAction(nameof(Index));
    }

    private ViewResult InvalidSteamId(string? steamId)
    {
        ViewData["SteamId"] = steamId;
        ModelState.AddModelError(nameof(steamId), "Podaj poprawny SteamID64, np. 76561198048632981.");
        return View(nameof(Index));
    }
}
