namespace DotaStats.Application.Match;

public interface IRecentMatchSource
{
    Task<IReadOnlyList<RecentMatchDto>> GetRecentMatches(long accountId, CancellationToken cancellationToken = default);
}

public class MatchDataException(string message, Exception? innerException = null)
    : Exception(message, innerException);
