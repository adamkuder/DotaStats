using DotaStats.Application.Mappings;
using DotaStats.Application.Player;
using DotaStats.Domain.Entities;

namespace DotaStats.Application.Tests;

public class PlayerMapperTests
{
    [Fact]
    public void CreatingPlayerDoesNotImportReadOnlyRelations()
    {
        var dto = new PlayerDto
        {
            AccountId = 123, PersonaName = "Test",
            MatchSummary = new() { Wins = 10, Losses = 5 },
            SyncState = new() { AccountId = 123, Status = "ProfileSynced" },
            MatchPlayers = [new() { MatchId = 1, Hero = new() { HeroId = 2, InternalName = "npc_dota_hero_axe", LocalizedName = "Axe" } }]
        };
        var entity = dto.ToEntity();
        Assert.Equal(123, entity.AccountId);
        Assert.Equal("Test", entity.PersonaName);
        Assert.Null(entity.SyncState);
        Assert.Null(entity.MatchSummary);
        Assert.Empty(entity.MatchPlayers);
    }

    [Fact]
    public void MappingEntityWithBackReferencesProducesSerializableDto()
    {
        var player = new DotaStats.Domain.Entities.Player { AccountId = 123 };
        player.SyncState = new() { AccountId = 123, Status = "ProfileSynced", Player = player };
        var hero = new Hero { HeroId = 2, InternalName = "npc_dota_hero_axe", LocalizedName = "Axe" };
        var match = new DotaStats.Domain.Entities.Match { MatchId = 1, DataStatus = "Details" };
        var participant = new MatchPlayer { MatchId = 1, Match = match, HeroId = 2, Hero = hero, AccountId = 123, Player = player, Kills = 7 };
        player.MatchPlayers.Add(participant);
        match.MatchPlayers.Add(participant);
        hero.MatchPlayers.Add(participant);
        var dto = player.ToDto();
        Assert.Equal(7, Assert.Single(dto.MatchPlayers).Kills);
        Assert.Equal("Axe", dto.MatchPlayers.Single().Hero.LocalizedName);
        Assert.Contains("ProfileSynced", System.Text.Json.JsonSerializer.Serialize(dto));
    }
}

