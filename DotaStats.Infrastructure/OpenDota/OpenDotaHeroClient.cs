using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotaStats.Application.Heroes;
using Microsoft.Extensions.Caching.Memory;

namespace DotaStats.Infrastructure.OpenDota;

public class OpenDotaHeroClient(HttpClient httpClient, IMemoryCache cache) : IHeroDataSource
{
    public async Task<IReadOnlyList<HeroOverviewDto>> GetHeroes(CancellationToken cancellationToken = default)
    {
        const string cacheKey = "OpenDota.HeroCatalog";
        if (cache.TryGetValue<IReadOnlyList<HeroOverviewDto>>(cacheKey, out var cached) && cached is not null)
            return cached;

        var data = await Get<HeroResponse[]>("heroStats", cancellationToken);
        if (data.Length == 0 || data.Any(hero => hero.Id <= 0 || string.IsNullOrWhiteSpace(hero.LocalizedName))
            || data.Select(hero => hero.Id).Distinct().Count() != data.Length)
            throw new HeroDataException("OpenDota zwróciło niepoprawny katalog bohaterów.");

        IReadOnlyList<HeroOverviewDto> heroes = data.Select(hero => new HeroOverviewDto
        {
            HeroId = hero.Id, Name = hero.LocalizedName!,
            ImageUrl = hero.Img?.StartsWith("/apps/dota2/", StringComparison.Ordinal) == true
                ? "https://cdn.cloudflare.steamstatic.com" + hero.Img : null,
            PrimaryAttribute = hero.PrimaryAttr ?? "", AttackType = hero.AttackType ?? "",
            Roles = hero.Roles ?? [], BaseStrength = hero.BaseStr, BaseAgility = hero.BaseAgi,
            BaseIntelligence = hero.BaseInt, MoveSpeed = hero.MoveSpeed, AttackRange = hero.AttackRange,
            BaseAttackMin = hero.BaseAttackMin, BaseAttackMax = hero.BaseAttackMax
        }).OrderBy(hero => hero.Name).ToList();
        cache.Set(cacheKey, heroes, TimeSpan.FromHours(1));
        return heroes;
    }

    public async Task<IReadOnlyList<PlayerHeroStatsDto>> GetPlayerHeroes(long accountId, CancellationToken cancellationToken = default)
    {
        var data = await Get<PlayerHeroResponse[]>($"players/{accountId}/heroes", cancellationToken);
        if (data.Any(stat => stat.HeroId <= 0 || stat.Games is null or < 0 || stat.Win is null or < 0
            || stat.Win > stat.Games || stat.LastPlayed < 0 || stat.LastPlayed > 253402300799))
            throw new HeroDataException("OpenDota zwróciło niepoprawne statystyki bohaterów.");
        return data.Select(stat => new PlayerHeroStatsDto
        {
            HeroId = stat.HeroId, Games = stat.Games!.Value, Wins = stat.Win!.Value,
            LastPlayedAt = stat.LastPlayed is > 0 ? DateTimeOffset.FromUnixTimeSeconds(stat.LastPlayed.Value) : null
        }).ToList();
    }

    private async Task<T> Get<T>(string path, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(path, cancellationToken);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new HeroDataException("Osiągnięto limit zapytań OpenDota. Spróbuj ponownie później.");
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken)
                ?? throw new HeroDataException("OpenDota nie zwróciło danych bohaterów.");
        }
        catch (HttpRequestException exception)
        {
            throw new HeroDataException("Nie udało się pobrać bohaterów z OpenDota. Spróbuj ponownie później.", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new HeroDataException("Przekroczono czas oczekiwania na dane OpenDota.", exception);
        }
        catch (JsonException exception)
        {
            throw new HeroDataException("OpenDota zwróciło niepoprawne dane bohaterów.", exception);
        }
    }

    private sealed class HeroResponse
    {
        public int Id { get; set; }
        [JsonPropertyName("localized_name")] public string? LocalizedName { get; set; }
        public string? Img { get; set; }
        [JsonPropertyName("primary_attr")] public string? PrimaryAttr { get; set; }
        [JsonPropertyName("attack_type")] public string? AttackType { get; set; }
        public string[]? Roles { get; set; }
        [JsonPropertyName("base_str")] public int? BaseStr { get; set; }
        [JsonPropertyName("base_agi")] public int? BaseAgi { get; set; }
        [JsonPropertyName("base_int")] public int? BaseInt { get; set; }
        [JsonPropertyName("move_speed")] public int? MoveSpeed { get; set; }
        [JsonPropertyName("attack_range")] public int? AttackRange { get; set; }
        [JsonPropertyName("base_attack_min")] public int? BaseAttackMin { get; set; }
        [JsonPropertyName("base_attack_max")] public int? BaseAttackMax { get; set; }
    }

    private sealed class PlayerHeroResponse
    {
        [JsonPropertyName("hero_id"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int HeroId { get; set; }
        public long? Games { get; set; }
        public long? Win { get; set; }
        [JsonPropertyName("last_played")] public long? LastPlayed { get; set; }
    }
}
