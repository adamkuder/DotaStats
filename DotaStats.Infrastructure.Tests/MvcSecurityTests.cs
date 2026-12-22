using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace DotaStats.Infrastructure.Tests;

public class MvcSecurityTests
{
    private const string Steam = "76561198859930573";
    private const string Profile = "/Players/Details?steamId=" + Steam;
    private const string Create = "/Players/Create";

    [Theory]
    [InlineData(Profile)]
    [InlineData("/Players/RecentMatches?steamId=" + Steam)]
    [InlineData("/Heroes?search=Axe")]
    [InlineData("/Heroes/Details/2")]
    [InlineData("/Heroes/Player?steamId=" + Steam)]
    [InlineData("/Matches/Details/100?steamId=" + Steam + "&fromProfile=true")]
    public async Task OnlyProtectedPostsRefreshSavedData(string url)
    {
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        var page = await browser.GetAsync(url);
        page.EnsureSuccessStatusCode();
        Assert.True(page.Headers.CacheControl?.NoStore);
        var html = await page.Content.ReadAsStringAsync();
        Assert.Contains("method=\"post\"", html);
        Assert.DoesNotContain("refresh=true", html);
        var calls = app.Api.Calls;
        Assert.True(calls > 0);

        var legacyUrl = url + (url.Contains('?') ? "&" : "?") + "refresh=true";
        (await browser.GetAsync(legacyUrl)).EnsureSuccessStatusCode();
        var rejected = await browser.PostAsync(url, new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal(calls, app.Api.Calls);

        app.Api.Revision++;
        var postForm = Regex.Matches(html, """<form [^>]*>""")
            .Select(match => match.Value)
            .First(tag => tag.Contains("method=\"post\"", StringComparison.OrdinalIgnoreCase));
        var action = Regex.Match(postForm, """action="([^"]+)"\s*""");
        Assert.True(action.Success);
        var result = await browser.PostAsync(WebUtility.HtmlDecode(action.Groups[1].Value), Form(html));
        result.EnsureSuccessStatusCode();
        Assert.True(app.Api.Calls > calls);
        var refreshed = await result.Content.ReadAsStringAsync();
        if (url == Profile)
            Assert.Contains("Player 2", refreshed);
        if (url.StartsWith("/Matches/", StringComparison.Ordinal))
            Assert.Contains($"steamId={Steam}#local-matches", refreshed);
    }

    [Fact]
    public async Task MatchRefreshRequiresTokenAndReturnsToPlayer()
    {
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        var page = await browser.GetStringAsync(Profile);
        const string url = "/Players/RefreshMatches";
        var fields = new Dictionary<string, string> { ["steamId"] = Steam };
        var rejected = await browser.PostAsync(url, new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        var response = await browser.PostAsync(url, Form(page, fields));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(Profile + "#local-matches", response.Headers.Location?.OriginalString);
        var profile = await browser.GetStringAsync(Profile);
        Assert.Contains("/Matches/Details/100", profile);
        Assert.Contains("fromProfile=true", profile);
    }

    [Fact]
    public async Task ProductionDoesNotSeedOrExposeManualCreation()
    {
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        using var db = app.CreateDatabase();
        Assert.Empty(await db.Players.ToListAsync());
        Assert.DoesNotContain(Create, await browser.GetStringAsync("/Players"));
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync(Create)).StatusCode);

        var tokenPage = await browser.GetStringAsync("/Heroes");
        var result = await browser.PostAsync(Create, Form(tokenPage, new() { ["AccountId"] = "42" }));
        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        Assert.Empty(await db.Players.ToListAsync());
    }

    [Fact]
    public async Task DevelopmentFormOnlyWritesAllowedFieldsAndHandlesDuplicates()
    {
        using var app = new MvcTestApplication("Development");
        using var browser = app.CreateBrowser();
        var html = await browser.GetStringAsync(Create);
        var fields = new Dictionary<string, string>
        {
            ["AccountId"] = "42",
            ["PersonaName"] = "Test",
            ["ProfileFetchedAt"] = "2026-01-01",
            ["RankTier"] = "80",
            ["SyncState.Status"] = "Synced"
        };

        using var db = app.CreateDatabase();
        var rejected = await browser.PostAsync(Create, new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Null(await db.Players.FindAsync(42L));

        var accepted = await browser.PostAsync(Create, Form(html, fields));
        Assert.Equal(HttpStatusCode.Redirect, accepted.StatusCode);
        var player = await db.Players.Include(p => p.SyncState).SingleAsync(p => p.AccountId == 42);
        Assert.Equal("76561197960265770", player.SteamId64);
        Assert.Equal("Test", player.PersonaName);
        Assert.Null(player.ProfileFetchedAt);
        Assert.Null(player.RankTier);
        Assert.Null(player.SyncState);

        var duplicate = await browser.PostAsync(Create, Form(html, fields));
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        Assert.Contains("identyfikatorem", await duplicate.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("AccountId", "4294967295")]
    [InlineData("SteamId64", Steam)]
    [InlineData("AvatarUrl", "https://example.org/avatar.png")]
    [InlineData("PersonaName", "12345678901234567890123456789012345678901234567890123456789012345")]
    public async Task InvalidManualProfilesAreNotSaved(string field, string value)
    {
        using var app = new MvcTestApplication("Development");
        using var browser = app.CreateBrowser();
        var html = await browser.GetStringAsync(Create);
        var fields = new Dictionary<string, string> { ["AccountId"] = "42" };
        fields[field] = value;
        using var db = app.CreateDatabase();
        var initial = await db.Players.CountAsync();
        var result = await browser.PostAsync(Create, Form(html, fields));
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(initial, await db.Players.CountAsync());
    }

    [Fact]
    public async Task ResponsesRestrictExternalContentAndKeepProfileScriptsLocal()
    {
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        var response = await browser.GetAsync(Profile);
        response.EnsureSuccessStatusCode();
        var csp = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("script-src 'self'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.DoesNotContain("unsafe-inline", csp);
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        var antiforgeryCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"),
            cookie => cookie.Contains("Antiforgery", StringComparison.Ordinal));
        Assert.Contains("secure", antiforgeryCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", antiforgeryCookie, StringComparison.OrdinalIgnoreCase);
        var html = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("/js/site.js", html);
        (await browser.GetAsync("/js/site.js")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task CachedProfileDoesNotExposeDiagnosticsOrLoadUntrustedAvatars()
    {
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        await browser.GetStringAsync(Profile);
        using var db = app.CreateDatabase();
        var player = await db.Players.Include(p => p.SyncState).SingleAsync();
        player.SyncState!.LastError = "Internal diagnostic details";
        player.PersonaName = "Jane <Doe>";
        player.AvatarUrl = "https://example.org/avatar.png";
        await db.SaveChangesAsync();

        var html = await browser.GetStringAsync(Profile);
        Assert.Contains("Jane &lt;Doe&gt;", html);
        Assert.DoesNotContain(player.SyncState.LastError, html);
        Assert.DoesNotContain(player.AvatarUrl, html);
    }

    [Fact]
    public async Task PostLimitReturnsRetryAfterAndDoesNotBlockReads()
    {
        using var app = new MvcTestApplication();
        using var browser = app.CreateBrowser();
        var html = await browser.GetStringAsync("/Heroes");
        for (var i = 0; i < 10; i++)
            (await browser.PostAsync("/Heroes", Form(html))).EnsureSuccessStatusCode();
        var calls = app.Api.Calls;
        var rejected = await browser.PostAsync("/Heroes", Form(html));
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter);
        (await browser.GetAsync("/Heroes")).EnsureSuccessStatusCode();
        Assert.Equal(calls, app.Api.Calls);
    }

    private static FormUrlEncodedContent Form(string html, Dictionary<string, string>? fields = null)
    {
        const string token = "__RequestVerificationToken";
        var match = Regex.Match(html, """name="__RequestVerificationToken"[^>]*value="([^"]+)"[^>]*>""");
        Assert.True(match.Success);
        fields ??= [];
        fields[token] = WebUtility.HtmlDecode(match.Groups[1].Value);
        return new FormUrlEncodedContent(fields);
    }
}
