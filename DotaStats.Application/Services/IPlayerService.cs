using DotaStats.Application.Player;

namespace DotaStats.Application.Services;

public interface IPlayerService
{
    Task<PlayerDto?> GetBySteamId(string steamId, CancellationToken cancellationToken = default);
    Task<bool> TryCreate(long accountId, string? personaName, string? avatarUrl, CancellationToken cancellationToken = default);
}
