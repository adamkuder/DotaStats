using DotaStats.Application.Heroes;
using DotaStats.Application.Match;
using DotaStats.Application.Player;
using DotaStats.Application.Synchronization;
using DotaStats.Infrastructure.OpenDota;

namespace DotaStats.Infrastructure.Synchronization;

public class DatabaseHeroSource(DotaDataStore store, OpenDotaHeroClient api, DataRefreshContext refresh) : IHeroDataSource
{
    private IReadOnlyList<HeroOverviewDto>? requestCatalog;

    public async Task<IReadOnlyList<HeroOverviewDto>> GetHeroes(CancellationToken cancellationToken = default)
    {
        if (requestCatalog is not null)
            return requestCatalog;
        if (!refresh.ForceRefresh && await store.ReadHeroes(cancellationToken) is { } saved)
            return requestCatalog = saved;
        var result = await api.GetHeroes(cancellationToken);
        await store.SaveHeroes(result, cancellationToken);
        requestCatalog = result;
        return result;
    }

    public async Task<IReadOnlyList<PlayerHeroStatsDto>> GetPlayerHeroes(long accountId, CancellationToken cancellationToken = default)
    {
        if (!refresh.ForceRefresh && await store.ReadPlayerHeroes(accountId, cancellationToken) is { } saved)
            return saved;
        var result = await api.GetPlayerHeroes(accountId, cancellationToken);
        await store.SavePlayerHeroes(accountId, result, cancellationToken);
        return result;
    }
}

public class DatabaseRecentMatchSource(DotaDataStore store, OpenDotaMatchClient api, DataRefreshContext refresh) : IRecentMatchSource
{
    public async Task<IReadOnlyList<RecentMatchDto>> GetRecentMatches(long accountId, CancellationToken cancellationToken = default)
    {
        if (!refresh.ForceRefresh && await store.ReadRecent(accountId, cancellationToken) is { } saved)
            return saved;
        var matches = await api.GetRecentMatches(accountId, cancellationToken);
        var result = matches
            .OrderByDescending(match => match.StartedAt)
            .Take(20)
            .ToList();
        await store.SaveRecent(accountId, result, cancellationToken);
        return result;
    }
}

public class DatabaseMatchDetailsSource(DotaDataStore store, OpenDotaMatchDetailsClient api, DataRefreshContext refresh) : IMatchDetailsSource
{
    public async Task<MatchDetailsDto?> GetMatchDetails(long matchId, CancellationToken cancellationToken = default)
    {
        if (!refresh.ForceRefresh && await store.ReadMatch(matchId, cancellationToken) is { } saved)
            return saved;
        var result = await api.GetMatchDetails(matchId, cancellationToken);
        if (result is not null)
            await store.SaveMatch(result, cancellationToken);
        return result;
    }
}

public class DatabasePlayerSource(DotaDataStore store, OpenDotaClient api, DataRefreshContext refresh) : IPlayerProfileSource
{
    // Profile persistence is handled by PlayerService and PlayerRepository.
    public Task<PlayerDto?> GetProfile(long accountId, string steamId, CancellationToken cancellationToken = default)
        => api.GetProfile(accountId, steamId, cancellationToken);

    public async Task<PlayerMatchSummaryDto> GetMatchSummary(long accountId, CancellationToken cancellationToken = default)
    {
        if (!refresh.ForceRefresh && await store.ReadSummary(accountId, cancellationToken) is { } saved)
            return saved;
        var result = await api.GetMatchSummary(accountId, cancellationToken);
        await store.SaveSummary(accountId, result, cancellationToken);
        return result;
    }
}
