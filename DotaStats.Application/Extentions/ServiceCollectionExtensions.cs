using DotaStats.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Text;

namespace DotaStats.Application.Extentions
{
    public static class ServiceCollectionExtensions
    {
        public static void AddApplication(this IServiceCollection services)
        {
            services.AddScoped<DotaStats.Application.Synchronization.DataRefreshContext>();
            services.AddScoped<IPlayerService, PlayerService>();
            services.AddScoped<DotaStats.Application.Heroes.HeroService>();
            services.AddScoped<DotaStats.Application.Match.RecentMatchService>();
            services.AddScoped<DotaStats.Application.Match.MatchDetailsService>();
            
        }
    }
}




