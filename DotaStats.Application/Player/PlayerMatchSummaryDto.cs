namespace DotaStats.Application.Player;

public class PlayerMatchSummaryDto
{
    public long Wins { get; set; }
    public long Losses { get; set; }
    public long TotalMatches => Wins + Losses;
}
