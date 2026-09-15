namespace DotaStats.Domain.Entities;

public class Hero
{
    public int HeroId { get; set; }
    public required string InternalName { get; set; }
    public required string LocalizedName { get; set; }
    public ICollection<MatchPlayer> MatchPlayers { get; set; } = new List<MatchPlayer>();
}
