using DotaStats.Application.Heroes;
using DotaStats.Application.Match;

namespace DotaStats.Application.Tests;

public class RecentMatchServiceTests
{
    [Fact]
    public async Task ReturnsLatestTwentyAndAttachesHeroes()
    {
        var source = new Source { Matches = Enumerable.Range(1, 25).Select(id => new RecentMatchDto
            { MatchId = id, HeroId = 2, StartedAt = DateTimeOffset.FromUnixTimeSeconds(id) }).ToList() };
        var result = await new RecentMatchService(source, source).GetRecentMatches("76561198859930573");
        Assert.Equal(899664845, source.AccountId);
        Assert.Equal(Enumerable.Range(6, 20).Reverse().Select(id => (long)id), result.Select(m => m.MatchId));
        Assert.All(result, match => Assert.Equal("Axe", match.Hero!.Name));
    }

    [Fact]
    public async Task EmptyHistorySkipsHeroLookup()
    {
        var source = new Source();
        Assert.Empty(await new RecentMatchService(source, source).GetRecentMatches("76561198859930573"));
        Assert.Equal(0, source.HeroCalls);
    }

    [Fact]
    public async Task HeroFailureDoesNotHideMatchHistory()
    {
        var source = new Source { FailHeroes = true, Matches = [new() { MatchId = 100, HeroId = 2 }] };
        var result = await new RecentMatchService(source, source).GetRecentMatches("76561198859930573");
        Assert.Equal(100, Assert.Single(result).MatchId);
        Assert.Null(result[0].Hero);
    }

    [Fact]
    public async Task CancellationIsNotSwallowedAsHeroFailure()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var source = new Source { Matches = [new() { MatchId = 100 }] };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new RecentMatchService(source, source).GetRecentMatches("76561198859930573", cancellation.Token));
    }

    private sealed class Source : IRecentMatchSource, IHeroDataSource
    {
        public IReadOnlyList<RecentMatchDto> Matches = [];
        public long AccountId;
        public int HeroCalls;
        public bool FailHeroes;
        public Task<IReadOnlyList<RecentMatchDto>> GetRecentMatches(long accountId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AccountId = accountId; return Task.FromResult(Matches);
        }
        public Task<IReadOnlyList<HeroOverviewDto>> GetHeroes(CancellationToken cancellationToken = default)
        {
            HeroCalls++;
            if (FailHeroes) throw new HeroDataException("Unavailable");
            return Task.FromResult<IReadOnlyList<HeroOverviewDto>>([new() { HeroId = 2, Name = "Axe" }]);
        }
        public Task<IReadOnlyList<PlayerHeroStatsDto>> GetPlayerHeroes(long accountId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
