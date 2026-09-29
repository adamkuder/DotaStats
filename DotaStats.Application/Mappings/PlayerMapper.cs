using DotaStats.Application.Player;
using Riok.Mapperly.Abstractions;
using Entities = DotaStats.Domain.Entities;

namespace DotaStats.Application.Mappings;

[Mapper]
[UseStaticMapper(typeof(MatchMapper))]
public static partial class PlayerMapper
{

    [MapperIgnoreTarget(nameof(PlayerDto.MatchSummaryError))]
    [MapperIgnoreSource(nameof(Entities.Player.HeroStats))]
    public static partial PlayerDto ToDto(this Entities.Player player);

    // Creating a player does not create match history or synchronization state.
    [MapperIgnoreSource(nameof(PlayerDto.MatchPlayers))]
    [MapperIgnoreSource(nameof(PlayerDto.SyncState))]
    [MapperIgnoreTarget(nameof(Entities.Player.MatchPlayers))]
    [MapperIgnoreTarget(nameof(Entities.Player.SyncState))]
    [MapperIgnoreTarget(nameof(Entities.Player.MatchSummary))]
    [MapperIgnoreSource(nameof(PlayerDto.MatchSummary))]
    [MapperIgnoreSource(nameof(PlayerDto.MatchSummaryError))]
    [MapperIgnoreTarget(nameof(Entities.Player.HeroStats))]
    public static partial Entities.Player ToEntity(this PlayerDto player);

    [MapperIgnoreSource(nameof(Entities.PlayerMatchSummary.AccountId))]
    [MapperIgnoreSource(nameof(Entities.PlayerMatchSummary.Player))]
    [MapperIgnoreSource(nameof(Entities.PlayerMatchSummary.TotalMatches))]
    public static partial PlayerMatchSummaryDto ToDto(this Entities.PlayerMatchSummary summary);

    [MapperIgnoreSource(nameof(Entities.PlayerSyncState.Player))]
    public static partial PlayerSyncStateDto ToDto(this Entities.PlayerSyncState syncState);
}




