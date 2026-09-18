using DotaStats.Application.Heroes;
using DotaStats.Application.Player;

namespace DotaStats.Application.Match;

public class RecentMatchService(IRecentMatchSource source, IHeroDataSource heroSource)
{
    public async Task<IReadOnlyList<RecentMatchDto>> GetRecentMatches(string steamId, CancellationToken cancellationToken = default)
    {
        if (!SteamId.TryGetAccountId(steamId, out var accountId))
            throw new ArgumentException("Niepoprawny SteamID64.", nameof(steamId));
        var matches = (await source.GetRecentMatches(accountId, cancellationToken))
            .OrderByDescending(match => match.StartedAt).ThenByDescending(match => match.MatchId)
            .Take(20).ToList();
        if (matches.Count == 0)
            return matches;
        try
        {
            var heroes = (await heroSource.GetHeroes(cancellationToken)).ToDictionary(hero => hero.HeroId);
            foreach (var match in matches)
                match.Hero = heroes.GetValueOrDefault(match.HeroId);
        }
        catch (HeroDataException)
        {
            // Match history remains available even when the hero catalog is unavailable.
        }
        return matches;
    }
}
