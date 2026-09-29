using DotaStats.Application.Match;
using Riok.Mapperly.Abstractions;
using Entities = DotaStats.Domain.Entities;

namespace DotaStats.Application.Mappings;

[Mapper]
public static partial class MatchMapper
{
    public static partial MatchDto ToDto(this Entities.Match match);

    [MapperIgnoreSource(nameof(Entities.MatchPlayer.Match))]
    [MapperIgnoreSource(nameof(Entities.MatchPlayer.Player))]
    public static partial MatchPlayerDto ToDto(this Entities.MatchPlayer matchPlayer);

    [MapperIgnoreSource(nameof(Entities.Hero.MatchPlayers))]
    [MapperIgnoreSource(nameof(Entities.Hero.ImageUrl))]
    [MapperIgnoreSource(nameof(Entities.Hero.PrimaryAttribute))]
    [MapperIgnoreSource(nameof(Entities.Hero.AttackType))]
    [MapperIgnoreSource(nameof(Entities.Hero.Roles))]
    [MapperIgnoreSource(nameof(Entities.Hero.BaseStrength))]
    [MapperIgnoreSource(nameof(Entities.Hero.BaseAgility))]
    [MapperIgnoreSource(nameof(Entities.Hero.BaseIntelligence))]
    [MapperIgnoreSource(nameof(Entities.Hero.MoveSpeed))]
    [MapperIgnoreSource(nameof(Entities.Hero.AttackRange))]
    [MapperIgnoreSource(nameof(Entities.Hero.BaseAttackMin))]
    [MapperIgnoreSource(nameof(Entities.Hero.BaseAttackMax))]
    [MapperIgnoreSource(nameof(Entities.Hero.FetchedAt))]
    [MapperIgnoreSource(nameof(Entities.Hero.PlayerHeroStats))]
    public static partial HeroDto ToDto(this Entities.Hero hero);
}

