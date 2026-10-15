namespace DotaStats.Domain.Entities;

public class MatchPlayer
{
    public long MatchId { get; set; }
    public short PlayerSlot { get; set; }
    public long? AccountId { get; set; }
    public string? PersonaName { get; set; }
    public int HeroId { get; set; }
    public MatchPlayerBuild? Build { get; set; }
    public int? Kills { get; set; }
    public int? Deaths { get; set; }
    public int? Assists { get; set; }
    public int? GoldPerMin { get; set; }
    public int? XpPerMin { get; set; }
    public int? LastHits { get; set; }
    public int? Denies { get; set; }
    public long? HeroDamage { get; set; }
    public long? TowerDamage { get; set; }
    public long? HeroHealing { get; set; }
    public Match Match { get; set; } = null!;
    public Player? Player { get; set; }
    public Hero Hero { get; set; } = null!;
}

