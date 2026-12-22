using System.Net;
using DotaStats.MVC.Models;
using Microsoft.EntityFrameworkCore;

namespace DotaStats.Infrastructure.Tests;

public class PlayerViewTests
{
    [Fact]
    public async Task SearchShowsOnlyFieldErrorsWithoutAnEmptyList()
    {
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        var page = await browser.GetStringAsync("/Players");
        Assert.DoesNotContain("validation-summary", page);
        Assert.DoesNotContain("Podaj poprawny SteamID64", page);

        var invalid = await browser.GetStringAsync("/Players?steamId=123");
        Assert.Contains("Podaj poprawny SteamID64", invalid);
        Assert.DoesNotContain("validation-summary", invalid);
        Assert.Equal(0, app.Api.Calls);
    }

    [Fact]
    public async Task SearchOffersProfileAndRecentMatchesForTheSameSteamId()
    {
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        var page = await browser.GetStringAsync("/Players");
        Assert.Contains("action=\"/Players\"", page);
        Assert.Contains("formaction=\"/Players/RecentMatches\"", page);
        Assert.Contains("name=\"steamId\"", page);

        const string steamId = "76561198859930573";
        var profile = await browser.GetAsync($"/Players?steamId={steamId}");
        Assert.Equal($"/Players/Details?steamId={steamId}", profile.Headers.Location?.OriginalString);
        var matches = await browser.GetStringAsync($"/Players/RecentMatches?steamId={steamId}");
        Assert.Contains("/Matches/Details/100", matches);
    }

    [Fact]
    public async Task MainMenuProvidesPlayerSearchAndMatchLookup()
    {
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        var menu = await browser.GetStringAsync("/");
        Assert.Contains("action=\"/Players\"", menu);
        Assert.Contains("formaction=\"/Players/RecentMatches\"", menu);
        Assert.Contains("href=\"/Matches\"", menu);
        Assert.Contains("href=\"/Heroes\"", menu);

        var lookup = await browser.GetStringAsync("/Matches");
        Assert.Contains("action=\"/Matches/Details\"", lookup);
        Assert.Contains("name=\"id\"", lookup);
        Assert.Equal(0, app.Api.Calls);

        var match = await browser.GetStringAsync("/Matches/Details?id=100");
        Assert.Contains("Zwycięstwo Radiant", WebUtility.HtmlDecode(match));
        Assert.Contains(">2023-11-14 22:13</time>", match);
        Assert.Contains("data-match-board", match);
        Assert.Contains("data-mode=\"equipment\"", match);
        Assert.Contains("data-mode=\"development\"", match);
        Assert.Contains("data-mode=\"all\"", match);
    }

    [Fact]
    public async Task ProfileShowsRecordAndLinksToTheSamePlayersStatistics()
    {
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        const string steamId = "76561198859930573";
        var profile = await browser.GetStringAsync($"/Players/Details?steamId={steamId}");
        Assert.Contains("max=\"4\" value=\"1\"", profile);
        Assert.Contains($"/Players/RecentMatches?steamId={steamId}", profile);
        Assert.Contains($"/Heroes/Player?steamId={steamId}", profile);
    }

    [Theory]
    [InlineData(null, "Brak rangi")]
    [InlineData(0, "Brak rangi")]
    [InlineData(11, "Herald I")]
    [InlineData(63, "Ancient III")]
    [InlineData(75, "Divine V")]
    [InlineData(80, "Immortal")]
    [InlineData(67, "Brak danych")]
    [InlineData(91, "Brak danych")]
    public void ProfileFormatsRankMedalAndLevel(int? tier, string expected) =>
        Assert.Equal(expected, PlayerRank.Format(tier));

    [Fact]
    public async Task ProfileDatesShowMinutesWithoutAnOffset()
    {
        const string url = "/Players/Details?steamId=76561198859930573";
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        await browser.GetStringAsync(url);
        using var db = app.CreateDatabase();
        var player = await db.Players.Include(p => p.SyncState).SingleAsync();
        var timestamp = new DateTimeOffset(2026, 12, 22, 11, 30, 45, TimeSpan.Zero);
        player.ProfileFetchedAt = timestamp;
        player.SyncState!.LastAttemptAt = timestamp.AddMinutes(-1);
        player.SyncState.LastSuccessfulSyncAt = timestamp.AddMinutes(1);
        player.SyncState.NextSyncAt = timestamp.AddHours(1);
        await db.SaveChangesAsync();

        var html = WebUtility.HtmlDecode(await browser.GetStringAsync(url));
        Assert.Contains(">2026-12-22 11:30</dd>", html);
        Assert.Contains(">2026-12-22 11:29</dd>", html);
        Assert.Contains(">2026-12-22 11:31</dd>", html);
        Assert.Contains(">2026-12-22 12:30</dd>", html);
        Assert.DoesNotContain("+00:00", html);
    }
}
