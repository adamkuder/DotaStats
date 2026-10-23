using DotaStats.Application.Mappings;
using DotaStats.Application.Player;
using DotaStats.Application.Synchronization;
using DotaStats.Domain.Interfaces;

namespace DotaStats.Application.Services;

public class PlayerService(
    IPlayerRepository playerRepository,
    IPlayerProfileSource profileSource,
    DataRefreshContext refresh) : IPlayerService
{
    public async Task<PlayerDto?> GetBySteamId(string steamId)
    {
        steamId = steamId.Trim();
        if (!SteamId.TryGetAccountId(steamId, out var accountId))
            throw new ArgumentException("Niepoprawny SteamID64.", nameof(steamId));

        var player = await playerRepository.GetBySteamId(steamId);
        if (player is not null && player.ProfileFetchedAt is not null && !refresh.ForceRefresh)
            return await AddMatchSummary(player.ToDto());

        var attemptAt = DateTimeOffset.UtcNow;
        var profile = await profileSource.GetProfile(accountId, steamId);
        if (profile is null)
            return null;

        var entity = profile.ToEntity();
        entity.SyncState = new Domain.Entities.PlayerSyncState
        {
            AccountId = accountId,
            Player = entity,
            LastAttemptAt = attemptAt,
            LastSuccessfulSyncAt = DateTimeOffset.UtcNow,
            Status = "ProfileSynced"
        };
        var savedPlayer = await playerRepository.SaveImportedProfile(entity);
        return await AddMatchSummary(savedPlayer.ToDto());
    }

    private async Task<PlayerDto> AddMatchSummary(PlayerDto player)
    {
        try
        {
            player.MatchSummary = await profileSource.GetMatchSummary(player.AccountId);
        }
        catch (PlayerSyncException exception)
        {
            // A statistics outage must not prevent displaying the saved profile.
            player.MatchSummaryError = exception.Message;
        }
        return player;
    }

    public async Task Create(PlayerDto player)
    {
        await playerRepository.Create(player.ToEntity());
    }
}
