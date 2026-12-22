using DotaStats.Application.Heroes;
using DotaStats.Application.Match;
using DotaStats.Application.Player;
using DotaStats.Domain.Interfaces;
using DotaStats.Infrastructure.OpenDota;
using DotaStats.Infrastructure.Persistence;
using DotaStats.Infrastructure.Repositories;
using DotaStats.Infrastructure.Seeders;
using DotaStats.Infrastructure.Synchronization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotaStats.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<DotaStatsDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DotaStatsDb")));

        services.AddScoped<DotaStatsSeeder>();
        services.AddScoped<DotaDataStore>();
        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IHeroDataSource, DatabaseHeroSource>();
        services.AddScoped<IRecentMatchSource, DatabaseRecentMatchSource>();
        services.AddScoped<IMatchDetailsSource, DatabaseMatchDetailsSource>();
        services.AddScoped<IPlayerProfileSource, DatabasePlayerSource>();

        services.AddOpenDotaClient<OpenDotaClient>();
        services.AddOpenDotaClient<OpenDotaHeroClient>();
        services.AddOpenDotaClient<OpenDotaMatchClient>();
        services.AddOpenDotaClient<OpenDotaMatchDetailsClient>();
    }

    private static void AddOpenDotaClient<T>(this IServiceCollection services) where T : class
    {
        services.AddHttpClient<T>(client =>
        {
            client.BaseAddress = new Uri("https://api.opendota.com/api/");
            client.Timeout = TimeSpan.FromSeconds(20);
            client.MaxResponseContentBufferSize = 8 * 1024 * 1024;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("DotaStats/1.0");
        }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            MaxConnectionsPerServer = 8
        });
    }
}
