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

namespace DotaStats.Infrastructure.Tests;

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
    public async Task IncompleteMatchResponseDoesNotReplaceSavedParticipants()
    {
        using var fixture = new Fixture();
        using (var scope = fixture.Scope())
            await scope.MatchSource.GetMatchDetails(100);

        fixture.Api.ResponseOverride = """{"match_id":100,"players":[]}""";
        using (var refresh = fixture.Scope(true))
            await Assert.ThrowsAsync<MatchDataException>(() => refresh.MatchSource.GetMatchDetails(100));

        using var read = fixture.Scope();
        Assert.Equal(2, (await read.MatchSource.GetMatchDetails(100))!.Players.Count);
    }

    [Fact]
    public async Task DuplicateHeroStatisticsAreRejectedBeforeWriting()
    {
        using var fixture = new Fixture();
        fixture.Api.ResponseOverride = """
            [{"hero_id":2,"games":1,"win":0},{"hero_id":2,"games":2,"win":1}]
            """;
        using var scope = fixture.Scope();
        await Assert.ThrowsAsync<HeroDataException>(() => scope.Heroes.GetPlayerHeroes(Account));
        Assert.Empty(await scope.Db.PlayerHeroStats.ToListAsync());
        Assert.Empty(await scope.Db.DataSyncStates.ToListAsync());
    }

    [Fact]
    public async Task CancelledProfileRequestDoesNotStartAnImport()
    {
        using var fixture = new Fixture();
        using var scope = fixture.Scope();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            scope.Players.GetBySteamId(Steam, cancellation.Token));
        Assert.Equal(0, fixture.Api.Calls);
        Assert.Empty(await scope.Db.Players.ToListAsync());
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

    }

    private sealed class Fixture : IDisposable
    {
        private readonly SqliteConnection connection = new("Data Source=:memory:");
        public readonly FakeOpenDotaApi Api = new();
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
        public Scope(DotaStatsDbContext db, FakeOpenDotaApi api, bool force)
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
}
