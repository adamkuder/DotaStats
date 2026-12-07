using DotaStats.Application.Match;
using DotaStats.Application.Player;
using DotaStats.Application.Services;
using DotaStats.Application.Synchronization;
using Microsoft.AspNetCore.Mvc;

namespace DotaStats.MVC.Controllers
{
    public class PlayersController : Controller
    {
        private readonly IPlayerService _playerService;

        public PlayersController(IPlayerService playerService)
        {
            _playerService = playerService;
        }
        [HttpGet]
        public IActionResult Index(string? steamId)
        {
            if (steamId is null)
            {
                return View();
            }

            steamId = steamId.Trim();
            ViewData["SteamId"] = steamId;
            if (!IsValidSteamId(steamId))
            {
                ModelState.AddModelError("steamId", "Podaj poprawny SteamID64, np. 76561198048632981.");
                return View();
            }

            return RedirectToAction(nameof(Details), new { steamId });
        }

        [HttpGet]
        public async Task<IActionResult> Details(string? steamId)
        {
            steamId = steamId?.Trim();
            if (string.IsNullOrEmpty(steamId))
            {
                return RedirectToAction(nameof(Index));
            }

            ViewData["SteamId"] = steamId;
            if (!IsValidSteamId(steamId))
            {
                ModelState.AddModelError("steamId", "Podaj poprawny SteamID64, np. 76561198048632981.");
                return View(nameof(Index));
            }

            PlayerDto? player;
            try
            {
                player = await _playerService.GetBySteamId(steamId);
            }
            catch (PlayerSyncException exception)
            {
                ModelState.AddModelError("steamId", exception.Message);
                return View(nameof(Index));
            }
            if (player is null)
            {
                ModelState.AddModelError("steamId", "OpenDota nie udostępnia profilu dla podanego SteamID.");
                return View(nameof(Index));
            }

            return View(player);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefreshMatches(string? steamId,
            [FromServices] RecentMatchService matchService, [FromServices] DataRefreshContext refresh,
            CancellationToken cancellationToken)
        {
            steamId = steamId?.Trim();
            if (string.IsNullOrEmpty(steamId) || !IsValidSteamId(steamId))
            {
                return RedirectToAction(nameof(Details), new { steamId });
            }

            refresh.ForceRefresh = true;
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

        [HttpGet]
        public async Task<IActionResult> RecentMatches(string? steamId,
            [FromServices] RecentMatchService matchService, CancellationToken cancellationToken)
        {
            steamId = steamId?.Trim();
            if (!SteamId.TryGetAccountId(steamId, out _))
            {
                ViewData["SteamId"] = steamId;
                ModelState.AddModelError("steamId", "Podaj poprawny SteamID64.");
                return View(nameof(Index));
            }
            ViewData["SteamId"] = steamId;
            try
            {
                return View(await matchService.GetRecentMatches(steamId!, cancellationToken));
            }
            catch (MatchDataException exception)
            {
                ViewData["Error"] = exception.Message;
                return View(new List<RecentMatchDto>());
            }
        }

        private static bool IsValidSteamId(string steamId)
        {
            return SteamId.TryGetAccountId(steamId, out _);
        }

        public IActionResult Create()
        {
            return View();
        }


        [HttpPost]
        public async Task<IActionResult> Create(PlayerDto player)
        {
            if (player.AccountId <= 0)
            {
                ModelState.AddModelError(nameof(PlayerDto.AccountId), "Account ID must be greater than zero.");
            }

            if (!ModelState.IsValid)
            {
                return View(player);
            }

            await _playerService.Create(player);
            return RedirectToAction("Index", "Home");
        }
    }
}






