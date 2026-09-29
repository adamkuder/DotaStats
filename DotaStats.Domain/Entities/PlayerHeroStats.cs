namespace DotaStats.Domain.Entities;

public class PlayerHeroStats
{
    public long AccountId { get; set; }
    public int HeroId { get; set; }
    public long Games { get; set; }
    public long Wins { get; set; }
    public long Losses => Games - Wins;
    public double? WinRate => Games == 0 ? null : 100.0 * Wins / Games;
    public DateTimeOffset? LastPlayedAt { get; set; }
    public DateTimeOffset? FetchedAt { get; set; }
    public Player Player { get; set; } = null!;
    public Hero Hero { get; set; } = null!;
}
