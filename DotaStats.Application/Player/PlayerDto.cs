using DotaStats.Application.Match;

namespace DotaStats.Application.Player;

public class PlayerDto
{
    public PlayerMatchSummaryDto? MatchSummary { get; set; }
    public string? MatchSummaryError { get; set; }
    public long AccountId { get; set; }
    public string? SteamId64 { get; set; }
    public string? PersonaName { get; set; }
    public string? AvatarUrl { get; set; }
    public int? RankTier { get; set; }
    public DateTimeOffset? ProfileFetchedAt { get; set; }
    public ICollection<MatchPlayerDto> MatchPlayers { get; set; } = new List<MatchPlayerDto>();
    public PlayerSyncStateDto? SyncState { get; set; }
}

