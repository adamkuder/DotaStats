using DotaStats.Domain.Entities;
using DotaStats.Domain.Interfaces;
using DotaStats.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DotaStats.Infrastructure.Repositories;

public class PlayerRepository(DotaStatsDbContext db) : IPlayerRepository
{
    public Task<Player?> GetBySteamId(string steamId, CancellationToken cancellationToken = default)
    {
        return db.Players.AsNoTracking()
            .Include(player => player.SyncState)
            .Include(player => player.MatchSummary)
            .Include(player => player.MatchPlayers)
                .ThenInclude(matchPlayer => matchPlayer.Hero)
            .SingleOrDefaultAsync(player => player.SteamId64 == steamId, cancellationToken);
    }

    public async Task<Player> SaveImportedProfile(Player player, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(player.SteamId64);
        ArgumentNullException.ThrowIfNull(player.SyncState);

        var existing = await db.Players.Include(p => p.SyncState)
            .SingleOrDefaultAsync(p => p.AccountId == player.AccountId, cancellationToken);
        if (existing is null)
        {
            db.Players.Add(player);
        }
        else
        {
            existing.SteamId64 = player.SteamId64;
            existing.PersonaName = player.PersonaName;
            existing.AvatarUrl = player.AvatarUrl;
            existing.RankTier = player.RankTier;
            existing.ProfileFetchedAt = player.ProfileFetchedAt;
            existing.SyncState ??= new PlayerSyncState { AccountId = existing.AccountId, Player = existing, Status = player.SyncState.Status };
            existing.SyncState.LastAttemptAt = player.SyncState.LastAttemptAt;
            existing.SyncState.LastSuccessfulSyncAt = player.SyncState.LastSuccessfulSyncAt;
            existing.SyncState.Status = player.SyncState.Status;
            existing.SyncState.LastError = null;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsDuplicateKey(exception))
        {
            // A concurrent import may have saved the same profile first.
            var target = existing ?? player;
            if (target.SyncState is not null)
                db.Entry(target.SyncState).State = EntityState.Detached;
            db.Entry(target).State = EntityState.Detached;

            var imported = await GetBySteamId(player.SteamId64, cancellationToken);
            if (imported?.AccountId == player.AccountId)
                return imported;
            throw;
        }

        return await GetBySteamId(player.SteamId64, cancellationToken)
            ?? throw new InvalidOperationException("Nie odnaleziono zapisanego profilu.");
    }

    public async Task<bool> TryCreate(Player player, CancellationToken cancellationToken = default)
    {
        if (await db.Players.AnyAsync(p => p.AccountId == player.AccountId || p.SteamId64 == player.SteamId64, cancellationToken))
            return false;

        db.Players.Add(player);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (IsDuplicateKey(exception))
        {
            db.Entry(player).State = EntityState.Detached;
            return false;
        }
    }

    private static bool IsDuplicateKey(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
