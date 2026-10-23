using DotaStats.Infrastructure.Synchronization;
using DotaStats.Infrastructure.OpenDota;
using DotaStats.Application.Player;
using DotaStats.Application.Match;
using DotaStats.Application.Heroes;
using DotaStats.Domain.Interfaces;
using DotaStats.Infrastructure.Persistence;
using DotaStats.Infrastructure.Repositories;
using DotaStats.Infrastructure.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotaStats.Infrastructure.Extensions
{
    public static class ServiceCollecionExtension
    {
        public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<DotaStatsDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DotaStatsDb")));

            services.AddScoped<DotaStatsSeeder>();
            services.AddScoped<DotaDataStore>();
            services.AddScoped<IHeroDataSource, DatabaseHeroSource>();
            services.AddScoped<IRecentMatchSource, DatabaseRecentMatchSource>();
            services.AddScoped<IMatchDetailsSource, DatabaseMatchDetailsSource>();
            services.AddScoped<IPlayerProfileSource, DatabasePlayerSource>();
            services.AddHttpClient<OpenDotaMatchDetailsClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });
            services.AddHttpClient<OpenDotaMatchClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });
            services.AddHttpClient<OpenDotaHeroClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });

            services.AddScoped<IPlayerRepository, PlayerRepository>();
            services.AddHttpClient<OpenDotaClient>(client =>
            {
                client.BaseAddress = new Uri("https://api.opendota.com/api/");
                client.Timeout = TimeSpan.FromSeconds(300);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
            });
        }
    }
}
