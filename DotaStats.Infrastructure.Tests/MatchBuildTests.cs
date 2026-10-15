using System.Net;
using DotaStats.Application.Match;
using DotaStats.Application.Synchronization;
using DotaStats.Infrastructure.OpenDota;
using DotaStats.Infrastructure.Persistence;
using DotaStats.Infrastructure.Synchronization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DotaStats.Infrastructure.Tests;

public class MatchBuildTests
{
    private const string FullBuild = """
        "level":25,"hero_variant":2,"item_0":1,"item_1":0,"backpack_0":999,
        "item_neutral":1,"item_neutral2":0,"ability_upgrades_arr":[5003,5003,999999],
        "purchase_log":[{"time":120,"key":"blink"},{"time":-90,"key":"blink","charges":2}],
        "neutral_item_history":[{"time":420,"item_neutral":"blink","item_neutral_enhancement":"unknown"}]
        """;

    [Fact]
    public async Task BuildSurvivesDatabaseRoundTripWithoutFurtherApiRequests()
    {
        using var fixture = new Fixture { Api = { Build = FullBuild } };
        await fixture.Load();
        var calls = fixture.Api.Calls;
        var player = Assert.Single((await fixture.Load()).Players);
        Assert.Equal(calls, fixture.Api.Calls);
        var build = Assert.IsType<MatchPlayerBuildDto>(player.Build);
        Assert.Equal(25, build.Level);
        Assert.Equal(2, build.HeroVariant);
        Assert.Equal(11, build.Items.Count);
        Assert.Equal("Blink Dagger", build.Items[0].Name);
        Assert.StartsWith("https://cdn.cloudflare.steamstatic.com/", build.Items[0].ImageUrl);
        Assert.Equal(0, build.Items[1].ItemId); // Empty is different from unavailable.
        Assert.Null(build.Items[2].ItemId);
        Assert.Equal(999, build.Items[6].ItemId);
        Assert.Null(build.Items[6].Name);
        Assert.True(build.HasPurchaseHistory);
        Assert.Equal(new int?[] { -90, 120 }, build.Purchases.Select(p => p.TimeSeconds));
        Assert.Equal(2, build.Purchases[0].Charges);
        Assert.True(build.HasAbilityUpgrades);
        Assert.Equal(new[] { 5003, 5003, 999999 }, build.AbilityUpgrades.Select(a => a.AbilityId));
        Assert.Equal(new[] { 1, 2, 3 }, build.AbilityUpgrades.Select(a => a.Order));
        Assert.Equal("Mana Break", build.AbilityUpgrades[0].Name);
        Assert.Null(build.AbilityUpgrades[2].Name);
        Assert.True(build.HasNeutralHistory);
        Assert.Equal("unknown", Assert.Single(build.NeutralHistory).EnhancementKey);
    }

    [Fact]
    public async Task RefreshReplacesBuildAndRecentMatchesDoNotEraseIt()
    {
        using var fixture = new Fixture { Api = { Build = FullBuild } };
        await fixture.Load();
        fixture.Api.Build = """
            "level":30,"item_0":0,"purchase_log":[],"ability_upgrades_arr":[],"neutral_item_history":[]
            """;
        await fixture.Load(force: true);
        using (var db = fixture.CreateDb())
        {
            await new DotaDataStore(db).SaveRecent(123,
                [new RecentMatchDto { MatchId = 100, HeroId = 1, PlayerSlot = 0, Kills = 5 }], default);
        }
        var calls = fixture.Api.Calls;
        var build = (await fixture.Load()).Players[0].Build!;
        Assert.Equal(calls, fixture.Api.Calls);
        Assert.Equal(30, build.Level);
        Assert.Equal(0, build.Items[0].ItemId);
        Assert.True(build.HasPurchaseHistory);
        Assert.Empty(build.Purchases);
        Assert.True(build.HasAbilityUpgrades);
        Assert.Empty(build.AbilityUpgrades);
        Assert.Empty(build.NeutralHistory);
    }

    [Fact]
    public async Task LegacyDetailsAreFetchedOnceToAddNewFields()
    {
        using var fixture = new Fixture { Api = { Build = FullBuild } };
        using (var db = fixture.CreateDb())
        {
            db.Matches.Add(new() { MatchId = 100, DataStatus = "Details" });
            await db.SaveChangesAsync();
        }
        Assert.Equal(25, (await fixture.Load()).Players[0].Build!.Level);
        var calls = fixture.Api.Calls;
        await fixture.Load();
        Assert.Equal(calls, fixture.Api.Calls);
    }

    [Fact]
    public async Task UnavailableHistoriesAreRememberedWithoutRepeatedRequests()
    {
        using var fixture = new Fixture();
        await fixture.Load();
        var calls = fixture.Api.Calls;
        var build = (await fixture.Load()).Players[0].Build!;
        Assert.Equal(calls, fixture.Api.Calls);
        Assert.False(build.HasPurchaseHistory);
        Assert.False(build.HasAbilityUpgrades);
        Assert.False(build.HasNeutralHistory);
        Assert.All(build.Items, item => Assert.Null(item.ItemId));
    }

    [Fact]
    public async Task CatalogFailureKeepsIdsAndDoesNotLoseMatchData()
    {
        using var fixture = new Fixture { Api = { Build = FullBuild, CatalogFailure = true } };
        await fixture.Load();
        var build = (await fixture.Load()).Players[0].Build!;
        Assert.Equal(1, build.Items[0].ItemId);
        Assert.Null(build.Items[0].Name);
        Assert.Equal("blink", build.Purchases[0].Key);
        Assert.Equal(5003, build.AbilityUpgrades[0].AbilityId);
    }

    private sealed class Fixture : IDisposable
    {
        private readonly SqliteConnection connection = new("Data Source=:memory:");
        public FakeApi Api { get; } = new();
        public Fixture()
        {
            connection.Open();
            using var db = CreateDb();
            db.Database.EnsureCreated();
        }
        public DotaStatsDbContext CreateDb() => new(new DbContextOptionsBuilder<DotaStatsDbContext>().UseSqlite(connection).Options);
        public async Task<MatchDetailsDto> Load(bool force = false)
        {
            using var db = CreateDb();
            using var http = new HttpClient(Api, false) { BaseAddress = new("https://api.opendota.com/api/") };
            var source = new DatabaseMatchDetailsSource(new(db), new(http), new DataRefreshContext { ForceRefresh = force });
            return (await source.GetMatchDetails(100))!;
        }
        public void Dispose() { connection.Dispose(); Api.Dispose(); }
    }

    private sealed class FakeApi : HttpMessageHandler
    {
        public string Build { get; set; } = "\"level\":null";
        public int Calls { get; private set; }
        public bool CatalogFailure { get; set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            var path = request.RequestUri!.AbsolutePath;
            if (CatalogFailure && path.Contains("constants/"))
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            var body = path switch
            {
                "/api/matches/100" => $$"""{"match_id":100,"players":[{"player_slot":0,"hero_id":1,"account_id":123,{{Build}}}]}""",
                "/api/constants/items" => """{"blink":{"id":1,"dname":"Blink Dagger","img":"/apps/dota2/images/dota_react/items/blink.png"}}""",
                "/api/constants/abilities" => """{"antimage_mana_break":{"dname":"Mana Break","img":"/apps/dota2/images/dota_react/abilities/antimage_mana_break.png"}}""",
                "/api/constants/ability_ids" => """{"5003":"antimage_mana_break"}""",
                _ => throw new InvalidOperationException(path)
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
        }
    }
}
