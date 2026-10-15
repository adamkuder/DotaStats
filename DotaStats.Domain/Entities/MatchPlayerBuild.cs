namespace DotaStats.Domain.Entities;

// Snapshot owned by one match participant; stored in a single JSON column.
public class MatchPlayerBuild
{
    public int? Level { get; set; }
    public int? HeroVariant { get; set; }
    public bool HasPurchaseHistory { get; set; }
    public bool HasAbilityUpgrades { get; set; }
    public bool HasNeutralHistory { get; set; }
    public List<MatchBuildItem> Items { get; set; } = [];
    public List<MatchPurchase> Purchases { get; set; } = [];
    public List<MatchAbilityUpgrade> AbilityUpgrades { get; set; } = [];
    public List<MatchNeutralItem> NeutralHistory { get; set; } = [];
}

public class MatchBuildItem
{
    public string Slot { get; set; } = "";
    public int? ItemId { get; set; }
    public string? Name { get; set; }
    public string? ImageUrl { get; set; }
}

public class MatchPurchase
{
    public int? TimeSeconds { get; set; }
    public string Key { get; set; } = "";
    public string? Name { get; set; }
    public string? ImageUrl { get; set; }
    public int? Charges { get; set; }
}

public class MatchAbilityUpgrade
{
    public int AbilityId { get; set; }
    public int Order { get; set; }
    public string? Name { get; set; }
    public string? ImageUrl { get; set; }
}

public class MatchNeutralItem
{
    public int? TimeSeconds { get; set; }
    public string? ItemKey { get; set; }
    public string? ItemName { get; set; }
    public string? EnhancementKey { get; set; }
    public string? EnhancementName { get; set; }
}