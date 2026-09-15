using System;
using System.Collections.Generic;
using System.Text;

namespace DotaStats.Domain.Interfaces
{
    public interface IPlayerRepository
    {
        Task<DotaStats.Domain.Entities.Player?> GetBySteamId(string steamId);
        Task<DotaStats.Domain.Entities.Player> SaveImportedProfile(DotaStats.Domain.Entities.Player player);
        Task Create(DotaStats.Domain.Entities.Player player);
    }
}


