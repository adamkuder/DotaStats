using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotaStats.Application.Match;

namespace DotaStats.Infrastructure.OpenDota;

public partial class OpenDotaMatchDetailsClient(HttpClient httpClient) : IMatchDetailsSource
{
    public async Task<MatchDetailsDto?> GetMatchDetails(long matchId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.GetAsync($"matches/{matchId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new MatchDataException("Osiągnięto limit zapytań OpenDota. Spróbuj ponownie później.");
            response.EnsureSuccessStatusCode();
            var data = await response.Content.ReadFromJsonAsync<DetailsResponse>(cancellationToken: cancellationToken);
            if (data is null || data.MatchId != matchId || data.StartTime is < 0 or > 253402300799
                || data.Duration < 0 || data.RadiantScore < 0 || data.DireScore < 0
                || data.Players is not { Length: > 0 and <= 256 }
                || data.Players.Any(p => p is null || p.PlayerSlot is not (>= 0 and <= 255)
                    || p.Kills < 0 || p.Deaths < 0 || p.Assists < 0)
                || data.Players.Select(p => p.PlayerSlot).Distinct().Count() != data.Players.Length)
                throw new MatchDataException("OpenDota zwróciło niepoprawne szczegóły meczu.");
            var catalog = await LoadBuildCatalog(data.Players, cancellationToken);
            return new MatchDetailsDto
            {
                MatchId = data.MatchId, DurationSeconds = data.Duration, RadiantWin = data.RadiantWin,
                RadiantScore = data.RadiantScore, DireScore = data.DireScore,
                StartedAt = data.StartTime is > 0 ? DateTimeOffset.FromUnixTimeSeconds(data.StartTime.Value) : null,
                Players = data.Players.Select(p => new MatchParticipantDto
                {
                    PlayerSlot = p.PlayerSlot, AccountId = p.AccountId, PersonaName = p.PersonaName,
                    Build = CreateBuild(p, catalog), HeroId = p.HeroId, Kills = p.Kills, Deaths = p.Deaths, Assists = p.Assists,
                    GoldPerMin = p.GoldPerMin, XpPerMin = p.XpPerMin, LastHits = p.LastHits,
                    Denies = p.Denies, HeroDamage = p.HeroDamage, TowerDamage = p.TowerDamage, HeroHealing = p.HeroHealing
                }).OrderBy(p => p.PlayerSlot).ToList()
            };
        }
        catch (HttpRequestException exception)
        {
            throw new MatchDataException("Nie udało się pobrać meczu z OpenDota. Spróbuj ponownie później.", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MatchDataException("Przekroczono czas oczekiwania na szczegóły meczu.", exception);
        }
        catch (JsonException exception)
        {
            throw new MatchDataException("OpenDota zwróciło niepoprawne dane meczu.", exception);
        }
    }

    private sealed class DetailsResponse
    {
        [JsonPropertyName("match_id")] public long MatchId { get; set; }
        [JsonPropertyName("start_time")] public long? StartTime { get; set; }
        public int? Duration { get; set; }
        [JsonPropertyName("radiant_win")] public bool? RadiantWin { get; set; }
        [JsonPropertyName("radiant_score")] public int? RadiantScore { get; set; }
        [JsonPropertyName("dire_score")] public int? DireScore { get; set; }
        public ParticipantResponse[]? Players { get; set; }
    }
    private sealed partial class ParticipantResponse
    {
        [JsonPropertyName("player_slot")] public int? PlayerSlot { get; set; }
        [JsonPropertyName("account_id")] public long? AccountId { get; set; }
        [JsonPropertyName("personaname")] public string? PersonaName { get; set; }
        [JsonPropertyName("hero_id")] public int HeroId { get; set; }
        public int? Kills { get; set; }
        public int? Deaths { get; set; }
        public int? Assists { get; set; }
        [JsonPropertyName("gold_per_min")] public int? GoldPerMin { get; set; }
        [JsonPropertyName("xp_per_min")] public int? XpPerMin { get; set; }
        [JsonPropertyName("last_hits")] public int? LastHits { get; set; }
        public int? Denies { get; set; }
        [JsonPropertyName("hero_damage")] public long? HeroDamage { get; set; }
        [JsonPropertyName("tower_damage")] public long? TowerDamage { get; set; }
        [JsonPropertyName("hero_healing")] public long? HeroHealing { get; set; }
    }
}
