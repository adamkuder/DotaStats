using DotaStats.Application.Player;
using DotaStats.Domain.Entities;
using DotaStats.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DotaStats.Infrastructure.Seeders;

public class DotaStatsSeeder(DotaStatsDbContext db)
{
    public async Task Seed(CancellationToken cancellationToken = default)
    {
        if (!await db.Database.CanConnectAsync(cancellationToken)
            || await db.Players.AnyAsync(cancellationToken)
            || await db.Heroes.AnyAsync(cancellationToken)
            || await db.Matches.AnyAsync(cancellationToken))
            return;

        const long firstAccount = 123456789;
        const long secondAccount = 987654321;

        db.Heroes.AddRange(
            new Hero { HeroId = 1, InternalName = "npc_dota_hero_antimage", LocalizedName = "Anti-Mage" },
            new Hero { HeroId = 2, InternalName = "npc_dota_hero_axe", LocalizedName = "Axe" });

        db.Players.AddRange(
            new Player
            {
                AccountId = firstAccount,
                PersonaName = "Player1",
                SteamId64 = SteamId.FromAccountId(firstAccount),
                SyncState = new PlayerSyncState { Status = "Synced", LastSuccessfulSyncAt = DateTimeOffset.UtcNow }
            },
            new Player
            {
                AccountId = secondAccount,
                PersonaName = "Player2",
                SteamId64 = SteamId.FromAccountId(secondAccount),
                SyncState = new PlayerSyncState { Status = "Pending" }
            });

        db.Matches.Add(new Match
        {
            MatchId = 1,
            DataStatus = "Completed",
            MatchPlayers =
            [
                new MatchPlayer { AccountId = firstAccount, PlayerSlot = 0, HeroId = 1 },
                new MatchPlayer { AccountId = secondAccount, PlayerSlot = 1, HeroId = 2 }
            ]
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
