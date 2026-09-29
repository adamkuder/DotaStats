using DotaStats.Application.Heroes;

namespace DotaStats.Application.Match;

public class MatchDetailsService(IMatchDetailsSource source, IHeroDataSource heroes)
{
    public async Task<MatchDetailsDto?> GetMatchDetails(long matchId, CancellationToken cancellationToken = default)
    {
        if (matchId <= 0) throw new ArgumentOutOfRangeException(nameof(matchId));
        var match = await source.GetMatchDetails(matchId, cancellationToken);
        if (match is null || match.Players.Count == 0) return match;
        try
        {
            var catalog = (await heroes.GetHeroes(cancellationToken)).ToDictionary(hero => hero.HeroId);
            foreach (var player in match.Players)
                player.Hero = catalog.GetValueOrDefault(player.HeroId);
        }
        catch (HeroDataException)
        {
            // Keep match statistics available when the hero catalog cannot be loaded.
        }
        return match;
    }
}
