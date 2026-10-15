namespace DotaStats.Domain.Entities;

public class Match
{
    public long MatchId { get; set; }
    public int DetailsVersion { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public int? DurationSeconds { get; set; }
    public int GameMode { get; set; }
    public int LobbyType { get; set; }
    public bool? RadiantWin { get; set; }
    public int? RadiantScore { get; set; }
    public int? DireScore { get; set; }
    public int? PatchId { get; set; }
    public DateTimeOffset FetchedAt { get; set; }
    public required string DataStatus { get; set; }
    public ICollection<MatchPlayer> MatchPlayers { get; set; } = new List<MatchPlayer>();
}

