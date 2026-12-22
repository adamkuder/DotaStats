using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotaStats.Application.Match;

namespace DotaStats.Infrastructure.OpenDota;

public class OpenDotaMatchClient(HttpClient httpClient) : IRecentMatchSource
{
    public async Task<IReadOnlyList<RecentMatchDto>> GetRecentMatches(long accountId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.GetAsync($"players/{accountId}/recentMatches", cancellationToken);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new MatchDataException("Osiągnięto limit zapytań OpenDota. Spróbuj ponownie później.");
            response.EnsureSuccessStatusCode();
            var data = await response.Content.ReadFromJsonAsync<MatchResponse[]>(cancellationToken: cancellationToken)
                ?? throw new MatchDataException("OpenDota nie zwróciło poprawnej historii meczów.");
            if (data.Any(match => match is null || match.MatchId <= 0 || match.StartTime is < 0 or > 253402300799
                || match.Duration < 0 || match.PlayerSlot is < 0 or > 255
                || match.Kills < 0 || match.Deaths < 0 || match.Assists < 0))
                throw new MatchDataException("OpenDota zwróciło niepoprawne dane meczu.");
            return data.Select(match => new RecentMatchDto
            {
                MatchId = match.MatchId, HeroId = match.HeroId,
                StartedAt = match.StartTime is > 0 ? DateTimeOffset.FromUnixTimeSeconds(match.StartTime.Value) : null,
                DurationSeconds = match.Duration, PlayerSlot = match.PlayerSlot, RadiantWin = match.RadiantWin,
                Kills = match.Kills, Deaths = match.Deaths, Assists = match.Assists
            }).ToList();
        }
        catch (HttpRequestException exception)
        {
            throw new MatchDataException("Nie udało się pobrać ostatnich meczów z OpenDota. Spróbuj ponownie później.", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MatchDataException("Przekroczono czas oczekiwania na ostatnie mecze.", exception);
        }
        catch (JsonException exception)
        {
            throw new MatchDataException("OpenDota zwróciło niepoprawną historię meczów.", exception);
        }
    }

    private sealed class MatchResponse
    {
        [JsonPropertyName("match_id")] public long MatchId { get; set; }
        [JsonPropertyName("hero_id")] public int HeroId { get; set; }
        [JsonPropertyName("start_time")] public long? StartTime { get; set; }
        [JsonPropertyName("duration")] public int? Duration { get; set; }
        [JsonPropertyName("player_slot")] public int? PlayerSlot { get; set; }
        [JsonPropertyName("radiant_win")] public bool? RadiantWin { get; set; }
        public int? Kills { get; set; }
        public int? Deaths { get; set; }
        public int? Assists { get; set; }
    }
}
