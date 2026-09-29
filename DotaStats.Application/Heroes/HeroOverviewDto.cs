namespace DotaStats.Application.Heroes;

public class HeroOverviewDto
{
    public int HeroId { get; set; }
    public string InternalName { get; set; } = string.Empty;
    public required string Name { get; set; }
    public string? ImageUrl { get; set; }
    public string PrimaryAttribute { get; set; } = "";
    public string AttackType { get; set; } = "";
    public IReadOnlyList<string> Roles { get; set; } = [];
    public int? BaseStrength { get; set; }
    public int? BaseAgility { get; set; }
    public int? BaseIntelligence { get; set; }
    public int? MoveSpeed { get; set; }
    public int? AttackRange { get; set; }
    public int? BaseAttackMin { get; set; }
    public int? BaseAttackMax { get; set; }
    public string AttributeLabel => PrimaryAttribute switch
    {
        "str" => "Siła", "agi" => "Zręczność", "int" => "Inteligencja",
        "all" => "Uniwersalny", _ => "Brak danych"
    };
    public string AttackLabel => AttackType switch
    {
        "Melee" => "Wręcz", "Ranged" => "Dystansowy", _ => "Brak danych"
    };
}

