using DotaStats.Domain.Entities;
using DotaStats.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace DotaStats.Infrastructure.Seeders
{
    public class DotaStatsSeeder
    {
        private readonly DotaStatsDbContext _dbContext;

        public DotaStatsSeeder(DotaStatsDbContext DbContext)
        {
            _dbContext = DbContext;
        }

        public async Task Seed()
        {
            if(await _dbContext.Database.CanConnectAsync())
            {


                if (!_dbContext.Heroes.Any())
                {
                    var heroes = new List<Hero>
                    {
                        new Hero
                        {
                            HeroId = 1,
                            InternalName = "npc_dota_hero_antimage",
                            LocalizedName = "Anti-Mage"
                        },
                        new Hero
                        {
                            HeroId = 2,
                            InternalName = "npc_dota_hero_axe",
                            LocalizedName = "Axe"
                        }
                    };
                    await _dbContext.Heroes.AddRangeAsync(heroes);
                    await _dbContext.SaveChangesAsync();
                }


                if (!_dbContext.Players.Any())
                {
                    var players = new List<Player>
                    {
                        new Player
                        {
                            AccountId = 123456789,
                            PersonaName = "Player1",
                            SteamId64 = "76561198000000001"
                        },
                        new Player
                        {
                            AccountId = 987654321,
                            PersonaName = "Player2",
                            SteamId64 = "76561198000000002"
                        }
                    };
                    await _dbContext.Players.AddRangeAsync(players);
                    await _dbContext.SaveChangesAsync();
                }
                if (!_dbContext.Matches.Any()) 
                {
                    var matches = new List<Match>
                    {
                        new Match
                        {
                            MatchId = 1,
                            DataStatus = "Completed",
                            MatchPlayers = new List<MatchPlayer>
                            {
                                new MatchPlayer
                                {
                                    AccountId = 123456789,
                                    PlayerSlot = 0,
                                    HeroId = 1
                                },
                                new MatchPlayer
                                {
                                    AccountId = 987654321,
                                    PlayerSlot = 1,
                                    HeroId = 2
                                }
                            }
                        }
                    };
                    await _dbContext.Matches.AddRangeAsync(matches);
                    await _dbContext.SaveChangesAsync();
                }

                if(!_dbContext.PlayerSyncStates.Any())
                {
                    var syncStates = new List<PlayerSyncState>
                    {
                        new PlayerSyncState
                        {
                            AccountId = 123456789,
                            Status = "Synced",
                            LastSuccessfulSyncAt = DateTimeOffset.UtcNow
                        },
                        new PlayerSyncState
                        {
                            AccountId = 987654321,
                            Status = "Pending"
                        }
                    };
                    await _dbContext.PlayerSyncStates.AddRangeAsync(syncStates);
                    await _dbContext.SaveChangesAsync();
                }
            }
        }
    }
}
