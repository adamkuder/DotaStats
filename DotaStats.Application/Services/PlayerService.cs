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
    public async Task<PlayerDto?> GetBySteamId(string steamId, CancellationToken cancellationToken = default)
    {
        steamId = steamId.Trim();
        if (!SteamId.TryGetAccountId(steamId, out var accountId))
            throw new ArgumentException("Niepoprawny SteamID64.", nameof(steamId));

        var player = await playerRepository.GetBySteamId(steamId, cancellationToken);
        if (player is not null && player.ProfileFetchedAt is not null && !refresh.ForceRefresh)
            return await AddMatchSummary(player.ToDto(), cancellationToken);

        var attemptAt = DateTimeOffset.UtcNow;
        var profile = await profileSource.GetProfile(accountId, steamId, cancellationToken);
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
        var savedPlayer = await playerRepository.SaveImportedProfile(entity, cancellationToken);
        return await AddMatchSummary(savedPlayer.ToDto(), cancellationToken);
    }

    private async Task<PlayerDto> AddMatchSummary(PlayerDto player, CancellationToken cancellationToken)
    {
        try
        {
            player.MatchSummary = await profileSource.GetMatchSummary(player.AccountId, cancellationToken);
        }
        catch (PlayerSyncException exception)
        {
            // A statistics outage must not prevent displaying the saved profile.
            player.MatchSummaryError = exception.Message;
        }
        return player;
    }

    public Task<bool> TryCreate(long accountId, string? personaName, string? avatarUrl, CancellationToken cancellationToken = default)
    {
        var player = new Domain.Entities.Player
        {
            AccountId = accountId,
            SteamId64 = SteamId.FromAccountId(accountId) ?? throw new ArgumentOutOfRangeException(nameof(accountId)),
            PersonaName = personaName?.Trim(),
            AvatarUrl = SteamAvatar.GetUrl(avatarUrl)
        };
        return playerRepository.TryCreate(player, cancellationToken);
    }
}
