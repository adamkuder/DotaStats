namespace DotaStats.Domain.Entities;

public class Player
{
    public long AccountId { get; set; }
    public string? SteamId64 { get; set; }
    public string? PersonaName { get; set; }
    public string? AvatarUrl { get; set; }
    public int? RankTier { get; set; }
    public DateTimeOffset? ProfileFetchedAt { get; set; }
    public ICollection<PlayerHeroStats> HeroStats { get; set; } = new List<PlayerHeroStats>();
    public ICollection<MatchPlayer> MatchPlayers { get; set; } = new List<MatchPlayer>();
    public PlayerMatchSummary? MatchSummary { get; set; }
    public PlayerSyncState? SyncState { get; set; }
}


