using DotaStats.Application.Player;

namespace DotaStats.Application.Heroes;

public class HeroService(IHeroDataSource source)
{
    public Task<IReadOnlyList<HeroOverviewDto>> GetHeroes(CancellationToken cancellationToken = default)
        => source.GetHeroes(cancellationToken);

    public async Task<IReadOnlyList<PlayerHeroStatsDto>> GetPlayerHeroes(string steamId, CancellationToken cancellationToken = default)
    {
        if (!SteamId.TryGetAccountId(steamId, out var accountId))
            throw new ArgumentException("Niepoprawny SteamID64.", nameof(steamId));

        var heroes = await source.GetHeroes(cancellationToken);
        var stats = await source.GetPlayerHeroes(accountId, cancellationToken);
        var catalog = heroes.ToDictionary(hero => hero.HeroId);
        foreach (var stat in stats)
            stat.Hero = catalog.GetValueOrDefault(stat.HeroId);
        return stats.Where(stat => stat.Games > 0)
            .OrderByDescending(stat => stat.Games).ThenBy(stat => stat.HeroName).ToList();
    }
}
