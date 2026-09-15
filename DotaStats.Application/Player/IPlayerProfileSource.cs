namespace DotaStats.Application.Player;

public interface IPlayerProfileSource
{
    Task<PlayerMatchSummaryDto> GetMatchSummary(long accountId);
    Task<PlayerDto?> GetProfile(long accountId, string steamId);
}

