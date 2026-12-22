namespace DotaStats.Application.Player;

public interface IPlayerProfileSource
{
    Task<PlayerMatchSummaryDto> GetMatchSummary(long accountId, CancellationToken cancellationToken = default);
    Task<PlayerDto?> GetProfile(long accountId, string steamId, CancellationToken cancellationToken = default);
}

