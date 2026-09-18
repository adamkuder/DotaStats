using DotaStats.Application.Heroes;

namespace DotaStats.Application.Match;

public class RecentMatchDto
{
    public long MatchId { get; set; }
    public int HeroId { get; set; }
    public HeroOverviewDto? Hero { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public int? DurationSeconds { get; set; }
    public int? PlayerSlot { get; set; }
    public bool? RadiantWin { get; set; }
    public int? Kills { get; set; }
    public int? Deaths { get; set; }
    public int? Assists { get; set; }
    public bool? Won => RadiantWin.HasValue && PlayerSlot is >= 0 and <= 255
        ? (PlayerSlot < 128) == RadiantWin.Value : null;
    public string DurationLabel => DurationSeconds is int seconds
        ? $"{seconds / 60}:{seconds % 60:00}" : "—";
}
