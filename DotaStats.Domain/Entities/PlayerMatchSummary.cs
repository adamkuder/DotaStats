namespace DotaStats.Domain.Entities;

public class PlayerMatchSummary
{
    public long AccountId { get; set; }
    public long Wins { get; set; }
    public long Losses { get; set; }
    public long TotalMatches => Wins + Losses;
    public Player Player { get; set; } = null!;
}
