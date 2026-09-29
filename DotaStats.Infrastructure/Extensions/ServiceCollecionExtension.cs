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
            services.AddScoped<DotaStats.Infrastructure.Synchronization.DotaDataStore>();
            services.AddScoped<DotaStats.Application.Heroes.IHeroDataSource, DotaStats.Infrastructure.Synchronization.DatabaseHeroSource>();
            services.AddScoped<DotaStats.Application.Match.IRecentMatchSource, DotaStats.Infrastructure.Synchronization.DatabaseRecentMatchSource>();
            services.AddScoped<DotaStats.Application.Match.IMatchDetailsSource, DotaStats.Infrastructure.Synchronization.DatabaseMatchDetailsSource>();
            services.AddScoped<DotaStats.Application.Player.IPlayerProfileSource, DotaStats.Infrastructure.Synchronization.DatabasePlayerSource>();
            services.AddHttpClient<DotaStats.Infrastructure.OpenDota.OpenDotaMatchDetailsClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });
            services.AddHttpClient<DotaStats.Infrastructure.OpenDota.OpenDotaMatchClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });
            services.AddHttpClient<DotaStats.Infrastructure.OpenDota.OpenDotaHeroClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });

            services.AddScoped<IPlayerRepository, PlayerRepository>();
            services.AddHttpClient<DotaStats.Infrastructure.OpenDota.OpenDotaClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(300);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });
        }
    }
}





