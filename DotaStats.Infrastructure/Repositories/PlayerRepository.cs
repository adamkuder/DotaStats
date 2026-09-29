using Microsoft.EntityFrameworkCore;
using DotaStats.Domain.Interfaces;
using DotaStats.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace DotaStats.Infrastructure.Repositories
{
    public class PlayerRepository : IPlayerRepository
    {
        private readonly DotaStatsDbContext _dbContext;

        public PlayerRepository(DotaStatsDbContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<DotaStats.Domain.Entities.Player?> GetBySteamId(string steamId)
        {
            return await _dbContext.Players
                .AsNoTracking()
                .Include(player => player.SyncState)
                .Include(player => player.MatchSummary)
                .Include(player => player.MatchPlayers)
                    .ThenInclude(matchPlayer => matchPlayer.Hero)
                .SingleOrDefaultAsync(player => player.SteamId64 == steamId);
        }

        public async Task<DotaStats.Domain.Entities.Player> SaveImportedProfile(DotaStats.Domain.Entities.Player player)
        {
            var existing = await _dbContext.Players.Include(p => p.SyncState)
                .SingleOrDefaultAsync(p => p.AccountId == player.AccountId);
            var target = existing ?? player;
            if (existing is null)
            {
                _dbContext.Players.Add(player);
            }
            else
            {
                existing.SteamId64 = player.SteamId64;
                existing.PersonaName = player.PersonaName;
                existing.AvatarUrl = player.AvatarUrl;
                existing.RankTier = player.RankTier;
                existing.ProfileFetchedAt = player.ProfileFetchedAt;
                if (existing.SyncState is null)
                {
                    existing.SyncState = player.SyncState;
                    if (existing.SyncState is not null)
                        existing.SyncState.Player = existing;
                }
                else
                {
                    existing.SyncState.LastAttemptAt = player.SyncState!.LastAttemptAt;
                    existing.SyncState.LastSuccessfulSyncAt = player.SyncState.LastSuccessfulSyncAt;
                    existing.SyncState.Status = player.SyncState.Status;
                    existing.SyncState.LastError = null;
                }
            }

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when
                (exception.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
            {
                // Another request may have imported the same profile concurrently.
                _dbContext.Entry(target).State = EntityState.Detached;
                if (target.SyncState is not null)
                    _dbContext.Entry(target.SyncState).State = EntityState.Detached;
                var imported = await GetBySteamId(player.SteamId64!);
                if (imported is not null && imported.AccountId == player.AccountId)
                    return imported;
                throw;
            }

            return (await GetBySteamId(player.SteamId64!))!;
        }

        public async Task Create(DotaStats.Domain.Entities.Player player)
        {
            // Here you would typically save the player to the database using your DbContext.
            // For example:
            _dbContext.Players.Add(player);
            await _dbContext.SaveChangesAsync();
        }
    }
}



