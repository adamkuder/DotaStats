namespace DotaStats.Application.Heroes;

public interface IHeroDataSource
{
    Task<IReadOnlyList<HeroOverviewDto>> GetHeroes(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlayerHeroStatsDto>> GetPlayerHeroes(long accountId, CancellationToken cancellationToken = default);
}

public class HeroDataException(string message, Exception? innerException = null)
    : Exception(message, innerException);
