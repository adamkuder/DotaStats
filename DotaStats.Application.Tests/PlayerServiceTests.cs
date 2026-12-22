using DotaStats.Application.Player;
using DotaStats.Application.Services;
using DotaStats.Application.Synchronization;
using DotaStats.Domain.Interfaces;
using Entity = DotaStats.Domain.Entities.Player;

namespace DotaStats.Application.Tests;

public class PlayerServiceTests
{
    private const string Steam = "76561198859930573";
    private const long Account = 899664845;

    [Fact]
    public async Task SavedProfileSkipsProfileSourceAndSave()
    {
        var repository = new Repository { Existing = SavedPlayer() };
        var source = new Source();
        var service = new PlayerService(repository, source, new());
        var result = await service.GetBySteamId(" " + Steam + " ");
        Assert.Equal("Saved", result!.PersonaName);
        Assert.Equal(Steam, repository.RequestedSteamId);
        Assert.Equal(0, source.ProfileCalls);
        Assert.Null(repository.Saved);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MissingOrPlaceholderProfileIsImported(bool placeholder)
    {
        var repository = new Repository { Existing = placeholder ? new Entity { AccountId = Account } : null };
        var source = new Source();
        var result = await new PlayerService(repository, source, new()).GetBySteamId(Steam);
        Assert.Equal("Imported", result!.PersonaName);
        Assert.Equal(1, source.ProfileCalls);
        Assert.Equal(Account, source.RequestedAccount);
        Assert.Equal("ProfileSynced", repository.Saved!.SyncState!.Status);
        Assert.Same(repository.Saved, repository.Saved.SyncState.Player);
        Assert.NotNull(repository.Saved.SyncState.LastSuccessfulSyncAt);
    }

    [Fact]
    public async Task ExplicitRefreshReplacesSavedProfile()
    {
        var repository = new Repository { Existing = SavedPlayer() };
        var source = new Source();
        var result = await new PlayerService(repository, source, new DataRefreshContext { ForceRefresh = true }).GetBySteamId(Steam);
        Assert.Equal("Imported", result!.PersonaName);
        Assert.Equal(1, source.ProfileCalls);
        Assert.NotNull(repository.Saved);
    }

    [Fact]
    public async Task MissingExternalProfileDoesNotWriteAnEmptyPlayer()
    {
        var repository = new Repository();
        var source = new Source { Missing = true };
        Assert.Null(await new PlayerService(repository, source, new()).GetBySteamId(Steam));
        Assert.Null(repository.Saved);
    }

    [Fact]
    public async Task StatisticsFailurePreservesSavedProfileAndSummary()
    {
        var repository = new Repository { Existing = SavedPlayer() };
        repository.Existing.MatchSummary = new() { Wins = 5, Losses = 3 };
        var source = new Source { FailSummary = true };
        var result = await new PlayerService(repository, source, new()).GetBySteamId(Steam);
        Assert.Equal("Saved", result!.PersonaName);
        Assert.Equal(8, result.MatchSummary!.TotalMatches);
        Assert.NotNull(result.MatchSummaryError);
    }

    [Fact]
    public async Task InvalidSteamIdIsRejectedBeforeAccessingDependencies()
    {
        var repository = new Repository();
        var source = new Source();
        await Assert.ThrowsAsync<ArgumentException>(() => new PlayerService(repository, source, new()).GetBySteamId("invalid"));
        Assert.Null(repository.RequestedSteamId);
        Assert.Equal(0, source.ProfileCalls);
    }

    private static Entity SavedPlayer() => new() { AccountId = Account, SteamId64 = Steam, PersonaName = "Saved", ProfileFetchedAt = DateTimeOffset.UtcNow };
    private sealed class Repository : IPlayerRepository
    {
        public Entity? Existing;
        public Entity? Saved;
        public string? RequestedSteamId;
        public Task<Entity?> GetBySteamId(string steamId, CancellationToken cancellationToken = default)
        {
            RequestedSteamId = steamId;
            return Task.FromResult(Existing);
        }

        public Task<Entity> SaveImportedProfile(Entity player, CancellationToken cancellationToken = default)
        {
            Saved = player;
            return Task.FromResult(player);
        }

        public Task<bool> TryCreate(Entity player, CancellationToken cancellationToken = default)
        {
            Saved = player;
            return Task.FromResult(true);
        }
    }
    private sealed class Source : IPlayerProfileSource
    {
        public int ProfileCalls;
        public long RequestedAccount;
        public bool Missing;
        public bool FailSummary;
        public Task<PlayerDto?> GetProfile(long accountId, string steamId, CancellationToken cancellationToken = default)
        {
            ProfileCalls++; RequestedAccount = accountId;
            return Task.FromResult<PlayerDto?>(Missing ? null : new() { AccountId = accountId, SteamId64 = steamId, PersonaName = "Imported", ProfileFetchedAt = DateTimeOffset.UtcNow });
        }
        public Task<PlayerMatchSummaryDto> GetMatchSummary(long accountId, CancellationToken cancellationToken = default)
        {
            if (FailSummary) throw new PlayerSyncException("Unavailable");
            return Task.FromResult(new PlayerMatchSummaryDto { Wins = 1, Losses = 2 });
        }
    }
}
