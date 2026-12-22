using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotaStats.Application.Player;

namespace DotaStats.Infrastructure.OpenDota;

public class OpenDotaClient(HttpClient httpClient) : IPlayerProfileSource
{
    public async Task<PlayerDto?> GetProfile(long accountId, string steamId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.GetAsync($"players/{accountId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new PlayerSyncException("Osiągnięto limit zapytań OpenDota. Spróbuj ponownie później.");
            response.EnsureSuccessStatusCode();

            var data = await response.Content.ReadFromJsonAsync<PlayerResponse>(cancellationToken: cancellationToken);
            if (data?.Profile is not { } profile)
                return null;
            if (profile.AccountId != accountId
                || (profile.SteamId is not null && profile.SteamId != steamId))
                throw new PlayerSyncException("OpenDota zwróciło profil z niezgodnym identyfikatorem.");

            return new PlayerDto
            {
                AccountId = accountId,
                SteamId64 = steamId,
                PersonaName = profile.PersonaName,
                AvatarUrl = SteamAvatar.GetUrl(profile.AvatarFull) ?? SteamAvatar.GetUrl(profile.Avatar),
                RankTier = data.RankTier,
                ProfileFetchedAt = DateTimeOffset.UtcNow
            };
        }
        catch (HttpRequestException exception)
        {
            throw new PlayerSyncException("Nie można połączyć się z OpenDota. Spróbuj ponownie później.", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new PlayerSyncException("Przekroczono czas oczekiwania na OpenDota. Spróbuj ponownie.", exception);
        }
        catch (JsonException exception)
        {
            throw new PlayerSyncException("OpenDota zwróciło niepoprawne dane profilu.", exception);
        }
    }

    public async Task<PlayerMatchSummaryDto> GetMatchSummary(long accountId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.GetAsync($"players/{accountId}/wl", cancellationToken);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new PlayerSyncException("Limit zapytań OpenDota. Liczba meczów jest chwilowo niedostępna.");
            response.EnsureSuccessStatusCode();
            var summary = await response.Content.ReadFromJsonAsync<WinLossResponse>(cancellationToken: cancellationToken);
            if (summary?.Win is not >= 0 || summary.Lose is not >= 0 || summary.Win > long.MaxValue - summary.Lose)
                throw new PlayerSyncException("OpenDota nie zwróciło poprawnej liczby meczów.");
            return new PlayerMatchSummaryDto { Wins = summary.Win.Value, Losses = summary.Lose.Value };
        }
        catch (HttpRequestException exception)
        {
            throw new PlayerSyncException("Nie udało się pobrać liczby meczów z OpenDota. Spróbuj odświeżyć stronę później.", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new PlayerSyncException("Przekroczono czas pobierania liczby meczów z OpenDota.", exception);
        }
        catch (JsonException exception)
        {
            throw new PlayerSyncException("OpenDota zwróciło niepoprawne statystyki meczów.", exception);
        }
    }

    private sealed class WinLossResponse
    {
        [JsonPropertyName("win")]
        public long? Win { get; set; }
        [JsonPropertyName("lose")]
        public long? Lose { get; set; }
    }

    private sealed class PlayerResponse
    {
        [JsonPropertyName("rank_tier")]
        public int? RankTier { get; set; }
        [JsonPropertyName("profile")]
        public ProfileResponse? Profile { get; set; }
    }

    private sealed class ProfileResponse
    {
        [JsonPropertyName("account_id")]
        public long? AccountId { get; set; }
        [JsonPropertyName("steamid")]
        public string? SteamId { get; set; }
        [JsonPropertyName("personaname")]
        public string? PersonaName { get; set; }
        [JsonPropertyName("avatarfull")]
        public string? AvatarFull { get; set; }
        [JsonPropertyName("avatar")]
        public string? Avatar { get; set; }
    }
}

