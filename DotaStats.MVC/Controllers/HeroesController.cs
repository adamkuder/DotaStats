using DotaStats.Application.Heroes;
using DotaStats.Application.Player;
using Microsoft.AspNetCore.Mvc;

namespace DotaStats.MVC.Controllers;

public class HeroesController(HeroService heroService) : Controller
{
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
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

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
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

    public async Task<IActionResult> Player(string? steamId, CancellationToken cancellationToken)
    {
        steamId = steamId?.Trim();
        if (!SteamId.TryGetAccountId(steamId, out _))
            return BadRequest("Podaj poprawny SteamID64.");
        ViewData["SteamId"] = steamId;
        try
        {
            return View(await heroService.GetPlayerHeroes(steamId!, cancellationToken));
        }
        catch (HeroDataException exception)
        {
            ViewData["Error"] = exception.Message;
            return View(new List<PlayerHeroStatsDto>());
        }
    }
}
