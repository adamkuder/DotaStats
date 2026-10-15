using DotaStats.Application.Heroes;

namespace DotaStats.Application.Match;

public class MatchDetailsDto
{
    public long MatchId { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public int? DurationSeconds { get; set; }
    public bool? RadiantWin { get; set; }
    public int? RadiantScore { get; set; }
    public int? DireScore { get; set; }
    public IReadOnlyList<MatchParticipantDto> Players { get; set; } = [];
    public string DurationLabel => DurationSeconds is int seconds ? $"{seconds / 60}:{seconds % 60:00}" : "—";
}

public class MatchParticipantDto
{
    public int? PlayerSlot { get; set; }
    public long? AccountId { get; set; }
    public string? SteamId64 => DotaStats.Application.Player.SteamId.FromAccountId(AccountId);
    public string? PersonaName { get; set; }
    public int HeroId { get; set; }
    public MatchPlayerBuildDto? Build { get; set; }
    public HeroOverviewDto? Hero { get; set; }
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
    public string Team => PlayerSlot switch { >= 0 and < 128 => "Radiant", >= 128 and <= 255 => "Dire", _ => "Nieznana drużyna" };
    public string DisplayName => !string.IsNullOrWhiteSpace(PersonaName) ? PersonaName
        : AccountId is > 0 and < uint.MaxValue ? $"Gracz #{AccountId}" : "Gracz anonimowy";
}

