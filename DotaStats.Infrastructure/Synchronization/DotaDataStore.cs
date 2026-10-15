using DotaStats.Application.Heroes;
using DotaStats.Application.Mappings;
using DotaStats.Application.Match;
using DotaStats.Application.Player;
using DotaStats.Domain.Entities;
using DotaStats.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Entities = DotaStats.Domain.Entities;

namespace DotaStats.Infrastructure.Synchronization;

public partial class DotaDataStore(DotaStatsDbContext db)
{
    private static readonly SemaphoreSlim WriteLock = new(1, 1);
    private Task<DataSyncState?> State(string key, CancellationToken ct) => db.DataSyncStates.AsNoTracking().SingleOrDefaultAsync(s => s.ResourceKey == key, ct);

    public async Task<IReadOnlyList<HeroOverviewDto>?> ReadHeroes(CancellationToken ct)
    {
        var state = await State("heroes", ct);
        if (state is null) return null;
        var ids = state.ItemIds.Select(id => (int)id).ToArray();
        var heroes = await db.Heroes.AsNoTracking().Where(h => ids.Contains(h.HeroId)).ToListAsync(ct);
        return heroes.Count == ids.Length ? heroes.Select(HeroDto).OrderBy(h => h.Name).ToList() : null;
    }

    public async Task<PlayerMatchSummaryDto?> ReadSummary(long id, CancellationToken ct)
    {
        var summary = await db.PlayerMatchSummaries.AsNoTracking().SingleOrDefaultAsync(s => s.AccountId == id, ct);
        return summary is null ? null : new() { Wins = summary.Wins, Losses = summary.Losses };
    }

    public async Task<IReadOnlyList<PlayerHeroStatsDto>?> ReadPlayerHeroes(long id, CancellationToken ct)
    {
        var rows = await db.PlayerHeroStats.AsNoTracking().Where(s => s.AccountId == id).ToListAsync(ct);
        if (rows.Count == 0 && await State($"player-heroes:{id}", ct) is null) return null;
        return rows.Select(s => new PlayerHeroStatsDto { HeroId = s.HeroId, Games = s.Games, Wins = s.Wins, LastPlayedAt = s.LastPlayedAt }).ToList();
    }

    public async Task<MatchDetailsDto?> ReadMatch(long id, CancellationToken ct)
    {
        var match = await db.Matches.AsNoTracking().Include(m => m.MatchPlayers)
            .SingleOrDefaultAsync(m => m.MatchId == id && m.DataStatus == "Details" && m.DetailsVersion >= 1, ct);
        return match is null ? null : new MatchDetailsDto
        {
            MatchId = id, StartedAt = match.StartedAt, DurationSeconds = match.DurationSeconds,
            RadiantWin = match.RadiantWin, RadiantScore = match.RadiantScore, DireScore = match.DireScore,
            Players = match.MatchPlayers.OrderBy(p => p.PlayerSlot).Select(p => new MatchParticipantDto
            {
                AccountId = p.AccountId, PlayerSlot = p.PlayerSlot, PersonaName = p.PersonaName, HeroId = p.HeroId, Build = p.Build.ToDto(),
                Kills = p.Kills, Deaths = p.Deaths, Assists = p.Assists, GoldPerMin = p.GoldPerMin, XpPerMin = p.XpPerMin,
                LastHits = p.LastHits, Denies = p.Denies, HeroDamage = p.HeroDamage, TowerDamage = p.TowerDamage, HeroHealing = p.HeroHealing
            }).ToList()
        };
    }

    public async Task<IReadOnlyList<RecentMatchDto>?> ReadRecent(long id, CancellationToken ct)
    {
        var state = await State($"recent:{id}", ct);
        if (state is null) return null;
        var rows = await db.MatchPlayers.AsNoTracking().Include(p => p.Match)
            .Where(p => p.AccountId == id && state.ItemIds.Contains(p.MatchId)).ToListAsync(ct);
        if (rows.Select(p => p.MatchId).Distinct().Count() != state.ItemIds.Count) return null;
        return rows.Select(p => new RecentMatchDto
        {
            MatchId = p.MatchId, HeroId = p.HeroId, PlayerSlot = p.PlayerSlot,
            StartedAt = p.Match.StartedAt, DurationSeconds = p.Match.DurationSeconds, RadiantWin = p.Match.RadiantWin,
            Kills = p.Kills, Deaths = p.Deaths, Assists = p.Assists
        }).OrderByDescending(m => m.StartedAt).Take(20).ToList();
    }

    private static HeroOverviewDto HeroDto(Hero h) => new()
    {
        HeroId = h.HeroId, InternalName = h.InternalName, Name = h.LocalizedName, ImageUrl = h.ImageUrl,
        PrimaryAttribute = h.PrimaryAttribute ?? "", AttackType = h.AttackType ?? "", Roles = h.Roles,
        BaseStrength = h.BaseStrength, BaseAgility = h.BaseAgility, BaseIntelligence = h.BaseIntelligence,
        MoveSpeed = h.MoveSpeed, AttackRange = h.AttackRange, BaseAttackMin = h.BaseAttackMin, BaseAttackMax = h.BaseAttackMax
    };

    private async Task<Entities.Player> EnsurePlayer(long id, CancellationToken ct)
    {
        var player = await db.Players.FindAsync([id], ct);
        if (player is not null) return player;
        player = new Entities.Player { AccountId = id, SteamId64 = SteamId.FromAccountId(id) };
        db.Players.Add(player);
        return player;
    }

    private async Task<Hero> EnsureHero(int id, CancellationToken ct)
    {
        var hero = await db.Heroes.FindAsync([id], ct);
        if (hero is not null) return hero;
        hero = new Hero { HeroId = id, InternalName = $"unknown_{id}", LocalizedName = $"Bohater #{id}" };
        db.Heroes.Add(hero);
        return hero;
    }

    private async Task Write(string key, List<long> ids, Func<Task> update, CancellationToken ct)
    {
        await WriteLock.WaitAsync(ct);
        try
        {
            // Serializable prevents competing application instances from inserting duplicate keys.
            await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
            await update();
            var state = await db.DataSyncStates.FindAsync([key], ct);
            if (state is null) { state = new DataSyncState { ResourceKey = key }; db.DataSyncStates.Add(state); }
            state.FetchedAt = DateTimeOffset.UtcNow;
            state.ItemIds = ids;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
        finally { WriteLock.Release(); }
    }

    public Task SaveHeroes(IReadOnlyList<HeroOverviewDto> heroes, CancellationToken ct) => Write("heroes", heroes.Select(h => (long)h.HeroId).ToList(), async () =>
    {
        foreach (var dto in heroes)
        {
            var hero = await EnsureHero(dto.HeroId, ct);
            hero.InternalName = string.IsNullOrWhiteSpace(dto.InternalName) ? hero.InternalName : dto.InternalName;
            hero.LocalizedName = dto.Name; hero.ImageUrl = dto.ImageUrl; hero.PrimaryAttribute = dto.PrimaryAttribute;
            hero.AttackType = dto.AttackType; hero.Roles = dto.Roles.ToList(); hero.BaseStrength = dto.BaseStrength;
            hero.BaseAgility = dto.BaseAgility; hero.BaseIntelligence = dto.BaseIntelligence; hero.MoveSpeed = dto.MoveSpeed;
            hero.AttackRange = dto.AttackRange; hero.BaseAttackMin = dto.BaseAttackMin; hero.BaseAttackMax = dto.BaseAttackMax;
            hero.FetchedAt = DateTimeOffset.UtcNow;
        }
    }, ct);

    public Task SaveSummary(long id, PlayerMatchSummaryDto dto, CancellationToken ct) => Write($"summary:{id}", [], async () =>
    {
        await EnsurePlayer(id, ct);
        var row = await db.PlayerMatchSummaries.FindAsync([id], ct);
        if (row is null) { row = new PlayerMatchSummary { AccountId = id }; db.PlayerMatchSummaries.Add(row); }
        row.Wins = dto.Wins; row.Losses = dto.Losses;
    }, ct);

    public Task SavePlayerHeroes(long id, IReadOnlyList<PlayerHeroStatsDto> rows, CancellationToken ct) => Write($"player-heroes:{id}", [], async () =>
    {
        await EnsurePlayer(id, ct);
        var existing = await db.PlayerHeroStats.Where(s => s.AccountId == id).ToDictionaryAsync(s => s.HeroId, ct);
        var ids = rows.Select(s => s.HeroId).ToHashSet();
        db.PlayerHeroStats.RemoveRange(existing.Values.Where(s => !ids.Contains(s.HeroId)));
        foreach (var dto in rows)
        {
            await EnsureHero(dto.HeroId, ct);
            if (!existing.TryGetValue(dto.HeroId, out var row))
            { row = new PlayerHeroStats { AccountId = id, HeroId = dto.HeroId }; db.PlayerHeroStats.Add(row); }
            row.Games = dto.Games; row.Wins = dto.Wins; row.LastPlayedAt = dto.LastPlayedAt; row.FetchedAt = DateTimeOffset.UtcNow;
        }
    }, ct);

    public Task SaveRecent(long id, IReadOnlyList<RecentMatchDto> rows, CancellationToken ct) => Write($"recent:{id}", rows.Select(m => m.MatchId).Distinct().ToList(), async () =>
    {
        await EnsurePlayer(id, ct);
        foreach (var dto in rows)
        {
            if (dto.PlayerSlot is not (>= 0 and <= 255)) throw new MatchDataException("Brak poprawnego miejsca gracza w meczu — nie zapisano niepełnej historii.");
            await EnsureHero(dto.HeroId, ct);
            var match = await db.Matches.FindAsync([dto.MatchId], ct);
            if (match is null) { match = new Entities.Match { MatchId = dto.MatchId, DataStatus = "Recent" }; db.Matches.Add(match); }
            if (match.DataStatus != "Details")
            { match.StartedAt = dto.StartedAt; match.DurationSeconds = dto.DurationSeconds; match.RadiantWin = dto.RadiantWin; match.FetchedAt = DateTimeOffset.UtcNow; }
            var participant = await db.MatchPlayers.FindAsync([dto.MatchId, (short)dto.PlayerSlot.Value], ct);
            if (participant is null)
            { participant = new MatchPlayer { MatchId = dto.MatchId, PlayerSlot = (short)dto.PlayerSlot.Value }; db.MatchPlayers.Add(participant); }
            participant.AccountId = id; participant.HeroId = dto.HeroId;
            participant.Kills = dto.Kills; participant.Deaths = dto.Deaths; participant.Assists = dto.Assists;
        }
    }, ct);

    public Task SaveMatch(MatchDetailsDto dto, CancellationToken ct) => Write($"match:{dto.MatchId}", [], async () =>
    {
        if (dto.Players.Any(p => p.PlayerSlot is not (>= 0 and <= 255)) || dto.Players.Select(p => p.PlayerSlot).Distinct().Count() != dto.Players.Count)
            throw new MatchDataException("Niepoprawne miejsca uczestników meczu — nie nadpisano danych.");
        var match = await db.Matches.Include(m => m.MatchPlayers).SingleOrDefaultAsync(m => m.MatchId == dto.MatchId, ct);
        if (match is null) { match = new Entities.Match { MatchId = dto.MatchId, DataStatus = "Details" }; db.Matches.Add(match); }
        match.StartedAt = dto.StartedAt; match.DurationSeconds = dto.DurationSeconds; match.RadiantWin = dto.RadiantWin;
        match.RadiantScore = dto.RadiantScore; match.DireScore = dto.DireScore; match.FetchedAt = DateTimeOffset.UtcNow; match.DataStatus = "Details"; match.DetailsVersion = 1;
        var slots = dto.Players.Select(p => (short)p.PlayerSlot!.Value).ToHashSet();
        db.MatchPlayers.RemoveRange(match.MatchPlayers.Where(p => !slots.Contains(p.PlayerSlot)).ToList());
        foreach (var p in dto.Players)
        {
            await EnsureHero(p.HeroId, ct);
            var account = p.AccountId is > 0 and < uint.MaxValue ? p.AccountId : null;
            if (account.HasValue) await EnsurePlayer(account.Value, ct);
            var row = match.MatchPlayers.SingleOrDefault(row => row.PlayerSlot == p.PlayerSlot);
            if (row is null) { row = new MatchPlayer { MatchId = dto.MatchId, PlayerSlot = (short)p.PlayerSlot!.Value }; match.MatchPlayers.Add(row); }
            row.AccountId = account ?? row.AccountId; row.PersonaName = p.PersonaName; row.HeroId = p.HeroId;
            row.Kills = p.Kills; row.Deaths = p.Deaths; row.Assists = p.Assists; row.GoldPerMin = p.GoldPerMin;
            row.XpPerMin = p.XpPerMin; row.LastHits = p.LastHits; row.Denies = p.Denies;
            row.HeroDamage = p.HeroDamage; row.TowerDamage = p.TowerDamage; row.HeroHealing = p.HeroHealing;
            row.Build = p.Build.ToEntity();
        }
    }, ct);
}

