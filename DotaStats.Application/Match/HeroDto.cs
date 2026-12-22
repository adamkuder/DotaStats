namespace DotaStats.Application.Match;

public class HeroDto
{
    public int HeroId { get; set; }
    public required string InternalName { get; set; }
    public string? ImageUrl { get; set; }
    public required string LocalizedName { get; set; }
}
