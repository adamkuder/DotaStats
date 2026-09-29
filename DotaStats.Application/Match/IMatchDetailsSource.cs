namespace DotaStats.Application.Match;

public interface IMatchDetailsSource
{
    Task<MatchDetailsDto?> GetMatchDetails(long matchId, CancellationToken cancellationToken = default);
}
