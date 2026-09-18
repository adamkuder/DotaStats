using DotaStats.Domain.Interfaces;
using DotaStats.Infrastructure.Persistence;
using DotaStats.Infrastructure.Repositories;
using DotaStats.Infrastructure.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace DotaStats.Infrastructure.Extensions
{
    public static class ServiceCollecionExtension
    {
        public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<DotaStatsDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DotaStatsDb")));

            services.AddScoped<DotaStatsSeeder>();
            services.AddMemoryCache();
            services.AddHttpClient<DotaStats.Application.Match.IRecentMatchSource, DotaStats.Infrastructure.OpenDota.OpenDotaMatchClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });
            services.AddHttpClient<DotaStats.Application.Heroes.IHeroDataSource, DotaStats.Infrastructure.OpenDota.OpenDotaHeroClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });

            services.AddScoped<IPlayerRepository, PlayerRepository>();
            services.AddHttpClient<DotaStats.Application.Player.IPlayerProfileSource, DotaStats.Infrastructure.OpenDota.OpenDotaClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(300);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });
        }
    }
}



