namespace DotaStats.Application.Match;

// Data available for equipment and hero development in a match.
public class MatchPlayerBuildDto
{
    public int? Level { get; set; }
    public int? HeroVariant { get; set; }
    public bool HasPurchaseHistory { get; set; }
    public bool HasAbilityUpgrades { get; set; }
    public bool HasNeutralHistory { get; set; }
    public List<MatchBuildItemDto> Items { get; set; } = [];
    public List<MatchPurchaseDto> Purchases { get; set; } = [];
    public List<MatchAbilityUpgradeDto> AbilityUpgrades { get; set; } = [];
    public List<MatchNeutralItemDto> NeutralHistory { get; set; } = [];
}

public class MatchBuildItemDto
{
    public string Slot { get; set; } = "";
    public int? ItemId { get; set; }
    public string? Name { get; set; }
    public string? ImageUrl { get; set; }
}

public class MatchPurchaseDto
{
    public int? TimeSeconds { get; set; }
    public string Key { get; set; } = "";
    public string? Name { get; set; }
    public string? ImageUrl { get; set; }
    public int? Charges { get; set; }
}

public class MatchAbilityUpgradeDto
{
    public int AbilityId { get; set; }
    public int Order { get; set; }
    public string? Name { get; set; }
    public string? ImageUrl { get; set; }
}

public class MatchNeutralItemDto
{
    public int? TimeSeconds { get; set; }
    public string? ItemKey { get; set; }
    public string? ItemName { get; set; }
    public string? EnhancementKey { get; set; }
    public string? EnhancementName { get; set; }
}