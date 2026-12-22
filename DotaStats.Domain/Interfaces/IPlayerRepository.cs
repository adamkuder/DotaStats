using DotaStats.Domain.Entities;

namespace DotaStats.Domain.Interfaces;

public interface IPlayerRepository
{
    Task<Player?> GetBySteamId(string steamId, CancellationToken cancellationToken = default);
    Task<Player> SaveImportedProfile(Player player, CancellationToken cancellationToken = default);
    Task<bool> TryCreate(Player player, CancellationToken cancellationToken = default);
}
