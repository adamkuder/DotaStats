using System.Net;
using DotaStats.Application.Heroes;
using DotaStats.Application.Match;
using DotaStats.Application.Services;
using DotaStats.Application.Synchronization;
using DotaStats.Infrastructure.OpenDota;
using DotaStats.Infrastructure.Persistence;
using DotaStats.Infrastructure.Repositories;
using DotaStats.Infrastructure.Synchronization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DotaStats.Persistence.Tests;

public class DatabaseFirstTests
{
    private const string Steam = "76561198859930573";
    private const long Account = 899664845;

    [Fact]
    public async Task EveryResourceIsSavedAndReadWithoutApiInANewScope()
    {
        using var fixture = new Fixture();
        using (var scope = fixture.Scope()) await scope.LoadAll();
        var calls = fixture.Api.Calls;
        using var read = fixture.Scope();
        await read.LoadAll();
        Assert.Equal(calls, fixture.Api.Calls);
        Assert.Equal(2, await read.Db.Heroes.CountAsync());
        Assert.Equal(2, await read.Db.Players.CountAsync());
        Assert.Single(await read.Db.Matches.ToListAsync());
        Assert.Equal(2, await read.Db.MatchPlayers.CountAsync());
        Assert.Single(await read.Db.PlayerMatchSummaries.ToListAsync());
        Assert.Single(await read.Db.PlayerHeroStats.ToListAsync());
        Assert.Equal("npc_dota_hero_axe", (await read.Db.Heroes.FindAsync(2))!.InternalName);
    }

    [Fact]
    public async Task RefreshUpdatesExistingRowsAndSubsequentReadUsesUpdatedDatabase()
    {
        using var fixture = new Fixture();
        using (var scope = fixture.Scope()) await scope.LoadAll();
        fixture.Api.Revision = 2;
        var before = fixture.Api.Calls;
        using (var refresh = fixture.Scope(true)) await refresh.LoadAll();
        Assert.True(fixture.Api.Calls > before);
        var after = fixture.Api.Calls;
        using var read = fixture.Scope();
        var profile = await read.Players.GetBySteamId(Steam);
        Assert.Equal("Player 2", profile!.PersonaName);
        Assert.Equal(2, profile.MatchSummary!.Wins);
        Assert.Equal(2, (await read.MatchSource.GetMatchDetails(100))!.Players[0].Kills);
        Assert.Equal(2, (await read.Heroes.GetPlayerHeroes(Account))[0].Wins);
        Assert.Equal(after, fixture.Api.Calls);
        Assert.Equal(2, await read.Db.MatchPlayers.CountAsync());
        Assert.Single(await read.Db.PlayerHeroStats.ToListAsync());
    }

    [Fact]
    public async Task EmptyCollectionsAreRememberedAndRefreshRemovesOldMembership()
    {
        using var fixture = new Fixture();
        using (var scope = fixture.Scope()) await scope.LoadAll();
        fixture.Api.Empty = true;
        using (var scope = fixture.Scope(true))
        {
            Assert.Empty(await scope.Recent.GetRecentMatches(Account));
            Assert.Empty(await scope.Heroes.GetPlayerHeroes(Account));
        }
        var calls = fixture.Api.Calls;
        using var read = fixture.Scope();
        Assert.Empty(await read.Recent.GetRecentMatches(Account));
        Assert.Empty(await read.Heroes.GetPlayerHeroes(Account));
        Assert.Equal(calls, fixture.Api.Calls);
        Assert.Empty(await read.Db.PlayerHeroStats.ToListAsync());
        Assert.Single(await read.Db.Matches.ToListAsync());
    }

    [Fact]
    public async Task RecentSummaryDoesNotMasqueradeAsFullMatchOrEraseDetailedStatistics()
    {
        using var fixture = new Fixture();
        using (var scope = fixture.Scope()) await scope.Recent.GetRecentMatches(Account);
        using (var scope = fixture.Scope())
        {
            Assert.Null(await scope.Store.ReadMatch(100, default));
            Assert.Equal(1234, (await scope.MatchSource.GetMatchDetails(100))!.Players[0].HeroDamage);
        }
        using (var scope = fixture.Scope(true)) await scope.Recent.GetRecentMatches(Account);
        using var read = fixture.Scope();
        Assert.Equal(1234, (await read.Store.ReadMatch(100, default))!.Players[0].HeroDamage);
    }

    [Fact]
    public async Task FailedRefreshDoesNotDeletePreviouslySavedData()
    {
        using var fixture = new Fixture();
        using (var scope = fixture.Scope()) await scope.LoadAll();
        fixture.Api.Status = HttpStatusCode.ServiceUnavailable;
        using (var scope = fixture.Scope(true))
            await Assert.ThrowsAsync<MatchDataException>(() => scope.MatchSource.GetMatchDetails(100));
        var calls = fixture.Api.Calls;
        using var read = fixture.Scope();
        Assert.NotNull(await read.MatchSource.GetMatchDetails(100));
        Assert.Equal(calls, fixture.Api.Calls);
    }

    [Fact]
    public async Task InvalidWriteRollsBackAllChangesAndDoesNotMarkResourceAsFetched()
    {
        using var fixture = new Fixture();
        using var scope = fixture.Scope();
        await Assert.ThrowsAsync<MatchDataException>(() => scope.Store.SaveRecent(Account,
            [new RecentMatchDto { MatchId = 100, HeroId = 2, PlayerSlot = 0 }, new RecentMatchDto { MatchId = 101, HeroId = 1 }], default));
        Assert.Empty(await scope.Db.Players.ToListAsync());
        Assert.Empty(await scope.Db.Matches.ToListAsync());
        Assert.Empty(await scope.Db.DataSyncStates.ToListAsync());
    }

    [Fact]
    public async Task AnonymousPlayersDoNotRequireFakeAccountsAndPlaceholderProfileIsFetched()
    {
        using var fixture = new Fixture();
        fixture.Api.Anonymous = true;
        using (var scope = fixture.Scope()) await scope.MatchSource.GetMatchDetails(100);
        using var read = fixture.Scope();
        Assert.Single(await read.Db.Players.ToListAsync());
        Assert.Null((await read.Db.Players.FindAsync(Account))!.ProfileFetchedAt);
        Assert.Equal("Player 1", (await read.Players.GetBySteamId(Steam))!.PersonaName);
    }

    [Fact]
    public void SqlServerModelGeneratesSynchronizationTableWithoutConnectingToDatabase()
    {
        using var db = new DotaStatsDbContext(new DbContextOptionsBuilder<DotaStatsDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=Unused;Trusted_Connection=True;").Options);
        var script = db.Database.GenerateCreateScript();
        Assert.Contains("CREATE TABLE [DataSyncStates]", script);
        Assert.Contains("[ItemIds]", script);
        Assert.True(db.Database.HasPendingModelChanges());
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("?refresh=false", false)]
    [InlineData("?refresh=true", true)]
    public void RefreshFilterOnlyBypassesDatabaseWhenExplicitlyRequested(string query, bool expected)
    {
        var context = new DataRefreshContext();
        var http = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        http.Request.QueryString = new Microsoft.AspNetCore.Http.QueryString(query);
        var action = new Microsoft.AspNetCore.Mvc.ActionContext(http,
            new Microsoft.AspNetCore.Routing.RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
        var executing = new Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext(action,
            new List<Microsoft.AspNetCore.Mvc.Filters.IFilterMetadata>(), new Dictionary<string, object?>(), new object());
        new DotaStats.MVC.Filters.DataRefreshFilter(context).OnActionExecuting(executing);
        Assert.Equal(expected, context.ForceRefresh);
        Assert.Equal("no-store", http.Response.Headers.CacheControl);
    }

    private sealed class Fixture : IDisposable
    {
        private readonly SqliteConnection connection = new("Data Source=:memory:");
        public readonly FakeApi Api = new();
        public Fixture()
        {
            connection.Open();
            using var db = CreateDb();
            db.Database.EnsureCreated();
        }
        private DotaStatsDbContext CreateDb() => new(new DbContextOptionsBuilder<DotaStatsDbContext>().UseSqlite(connection).Options);
        public Scope Scope(bool force = false) => new(CreateDb(), Api, force);
        public void Dispose() { connection.Dispose(); Api.Dispose(); }
    }

    private sealed class Scope : IDisposable
    {
        public DotaStatsDbContext Db { get; }
        public DotaDataStore Store { get; }
        public DatabaseHeroSource Heroes { get; }
        public DatabaseRecentMatchSource Recent { get; }
        public DatabaseMatchDetailsSource MatchSource { get; }
        public PlayerService Players { get; }
        private readonly HttpClient http;
        public Scope(DotaStatsDbContext db, FakeApi api, bool force)
        {
            Db = db; Store = new(db);
            var refresh = new DataRefreshContext { ForceRefresh = force };
            http = new HttpClient(api, false) { BaseAddress = new Uri("https://api.opendota.com/api/") };
            Heroes = new(Store, new OpenDotaHeroClient(http), refresh);
            Recent = new(Store, new OpenDotaMatchClient(http), refresh);
            MatchSource = new(Store, new OpenDotaMatchDetailsClient(http), refresh);
            Players = new(new PlayerRepository(db), new DatabasePlayerSource(Store, new OpenDotaClient(http), refresh), refresh);
        }
        public async Task LoadAll()
        {
            Assert.NotNull(await Players.GetBySteamId(Steam));
            Assert.NotEmpty(await Heroes.GetHeroes());
            Assert.NotEmpty(await Heroes.GetPlayerHeroes(Account));
            Assert.NotEmpty(await Recent.GetRecentMatches(Account));
            Assert.NotNull(await MatchSource.GetMatchDetails(100));
        }
        public void Dispose() { Db.Dispose(); http.Dispose(); }
    }

    private sealed class FakeApi : HttpMessageHandler
    {
        public int Calls;
        public int Revision = 1;
        public bool Empty;
        public bool Anonymous;
        public HttpStatusCode Status = HttpStatusCode.OK;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            var body = request.RequestUri!.AbsolutePath switch
            {
                "/api/heroStats" => """[{"id":1,"name":"npc_dota_hero_antimage","localized_name":"Anti-Mage","roles":["Carry"]},{"id":2,"name":"npc_dota_hero_axe","localized_name":"Axe","roles":["Initiator"]}]""",
                "/api/players/899664845" => $$$"""{"profile":{"account_id":899664845,"steamid":"76561198859930573","personaname":"Player {{{Revision}}}"}}""",
                "/api/players/899664845/wl" => $$$"""{"win":{{{Revision}}},"lose":3}""",
                "/api/players/899664845/heroes" => Empty ? "[]" : $$$"""[{"hero_id":2,"games":10,"win":{{{Revision}}},"last_played":1700000000}]""",
                "/api/players/899664845/recentMatches" => Empty ? "[]" : $$$"""[{"match_id":100,"hero_id":2,"start_time":1700000000,"duration":1200,"player_slot":0,"radiant_win":true,"kills":{{{Revision}}},"deaths":1,"assists":2}]""",
                "/api/matches/100" => $$$"""{"match_id":100,"start_time":1700000000,"duration":1200,"radiant_win":true,"radiant_score":20,"dire_score":10,"players":[{"player_slot":0,"account_id":899664845,"hero_id":2,"kills":{{{Revision}}},"hero_damage":1234},{"player_slot":128,"account_id":{{{(Anonymous ? "null" : "123")}}},"hero_id":1,"kills":0}]}""",
                _ => throw new Exception("Unexpected API path: " + request.RequestUri)
            };
            return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(body) });
        }
    }
}


