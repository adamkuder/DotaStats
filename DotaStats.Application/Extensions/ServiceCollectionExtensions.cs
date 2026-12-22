using DotaStats.Application.Heroes;
using DotaStats.Application.Match;
using DotaStats.Application.Services;
using DotaStats.Application.Synchronization;
using Microsoft.Extensions.DependencyInjection;

namespace DotaStats.Application.Extensions;

public static class ServiceCollectionExtensions
{
    public static void AddApplication(this IServiceCollection services)
    {
        services.AddScoped<DataRefreshContext>();
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<HeroService>();
        services.AddScoped<RecentMatchService>();
        services.AddScoped<MatchDetailsService>();
    }
}
