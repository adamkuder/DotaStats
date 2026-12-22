using DotaStats.Application.Heroes;
using DotaStats.Application.Player;
using DotaStats.MVC.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DotaStats.MVC.Controllers;

[EnableRateLimiting(RequestProtection.DataPolicy)]
public class HeroesController(HeroService heroService) : Controller
{
    [AcceptVerbs("GET", "POST")]
    [ServiceFilter<DataRefreshFilter>]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        if (search?.Length > 80)
            return BadRequest("Wyszukiwana nazwa może mieć najwyżej 80 znaków.");

        ViewData["Search"] = search;
        try
        {
            var heroes = await heroService.GetHeroes(cancellationToken);
            ViewData["Total"] = heroes.Count;
            var searchTerm = search?.Trim();
            if (string.IsNullOrEmpty(searchTerm))
                return View(heroes.ToList());

            var matchingHeroes = heroes
                .Where(hero => hero.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return View(matchingHeroes);
        }
        catch (HeroDataException exception)
        {
            ViewData["Error"] = exception.Message;
            return View(new List<HeroOverviewDto>());
        }
    }

    [AcceptVerbs("GET", "POST")]
    [ServiceFilter<DataRefreshFilter>]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
            return BadRequest("Podaj poprawny identyfikator bohatera.");

        try
        {
            var heroes = await heroService.GetHeroes(cancellationToken);
            var hero = heroes.SingleOrDefault(hero => hero.HeroId == id);
            return hero is null ? NotFound() : View(hero);
        }
        catch (HeroDataException exception)
        {
            ViewData["Error"] = exception.Message;
            return View("Index", new List<HeroOverviewDto>());
        }
    }

    [AcceptVerbs("GET", "POST")]
    [ServiceFilter<DataRefreshFilter>]
    public async Task<IActionResult> Player(string? steamId, CancellationToken cancellationToken)
    {
        steamId = steamId?.Trim();
        if (steamId is null || !SteamId.TryGetAccountId(steamId, out _))
            return BadRequest("Podaj poprawny SteamID64.");
        ViewData["SteamId"] = steamId;
        try
        {
            return View(await heroService.GetPlayerHeroes(steamId, cancellationToken));
        }
        catch (HeroDataException exception)
        {
            ViewData["Error"] = exception.Message;
            return View(new List<PlayerHeroStatsDto>());
        }
    }
}
