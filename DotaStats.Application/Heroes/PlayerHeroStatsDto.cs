namespace DotaStats.Application.Heroes;

public class PlayerHeroStatsDto
{
    public int HeroId { get; set; }
    public long Games { get; set; }
    public long Wins { get; set; }
    public long Losses => Games - Wins;
    public double? WinRate => Games == 0 ? null : 100.0 * Wins / Games;
    public DateTimeOffset? LastPlayedAt { get; set; }
    public HeroOverviewDto? Hero { get; set; }
    public string HeroName => Hero?.Name ?? $"Bohater #{HeroId}";
}
