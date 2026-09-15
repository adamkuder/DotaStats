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
    public static partial HeroDto ToDto(this Entities.Hero hero);
}
