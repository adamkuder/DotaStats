namespace DotaStats.Domain.Entities;

public class Hero
{
    public int HeroId { get; set; }
    public required string InternalName { get; set; }
    public required string LocalizedName { get; set; }
    public string? ImageUrl { get; set; }
    public string? PrimaryAttribute { get; set; }
    public string? AttackType { get; set; }
    public List<string> Roles { get; set; } = [];
    public int? BaseStrength { get; set; }
    public int? BaseAgility { get; set; }
    public int? BaseIntelligence { get; set; }
    public int? MoveSpeed { get; set; }
    public int? AttackRange { get; set; }
    public int? BaseAttackMin { get; set; }
    public int? BaseAttackMax { get; set; }
    public DateTimeOffset? FetchedAt { get; set; }
    public ICollection<PlayerHeroStats> PlayerHeroStats { get; set; } = new List<PlayerHeroStats>();
    public ICollection<MatchPlayer> MatchPlayers { get; set; } = new List<MatchPlayer>();
}

