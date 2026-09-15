using DotaStats.Application.Player;
using System;
using System.Collections.Generic;
using System.Text;

namespace DotaStats.Application.Services
{
    public interface IPlayerService
    {
        Task<PlayerDto?> GetBySteamId(string steamId);
        public Task Create(PlayerDto player);
    }
}


