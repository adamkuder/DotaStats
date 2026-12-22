using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotaStats.Application.Match;

namespace DotaStats.Infrastructure.OpenDota;

public partial class OpenDotaMatchDetailsClient
{
    private async Task<BuildCatalog> LoadBuildCatalog(ParticipantResponse[] players, CancellationToken ct)
    {
        var needsItems = players.Any(p => p.Item0 > 0 || p.Item1 > 0 || p.Item2 > 0 || p.Item3 > 0
            || p.Item4 > 0 || p.Item5 > 0 || p.Backpack0 > 0 || p.Backpack1 > 0 || p.Backpack2 > 0
            || p.ItemNeutral > 0 || p.ItemNeutral2 > 0 || p.PurchaseLog?.Length > 0 || p.NeutralItemHistory?.Length > 0);
        var needsAbilities = players.Any(p => p.AbilityUpgrades?.Length > 0);
        var itemsTask = needsItems ? ReadCatalog<CatalogEntry>("items", ct) : Task.FromResult(new Dictionary<string, CatalogEntry>());
        var abilitiesTask = needsAbilities ? ReadCatalog<CatalogEntry>("abilities", ct) : Task.FromResult(new Dictionary<string, CatalogEntry>());
        var idsTask = needsAbilities ? ReadCatalog<string>("ability_ids", ct) : Task.FromResult(new Dictionary<string, string>());
        await Task.WhenAll(itemsTask, abilitiesTask, idsTask);
        return new BuildCatalog(await itemsTask, await abilitiesTask, await idsTask);
    }

    private async Task<Dictionary<string, T>> ReadCatalog<T>(string name, CancellationToken ct)
    {
        try
        {
            return await httpClient.GetFromJsonAsync<Dictionary<string, T>>($"constants/{name}", ct) ?? [];
        }
        // Metadata is optional: preserve the match and display IDs when the catalog is unavailable.
        catch (HttpRequestException) { return []; }
        catch (JsonException) { return []; }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return []; }
    }

    private static MatchPlayerBuildDto CreateBuild(ParticipantResponse p, BuildCatalog catalog)
    {
        var slots = new (string Slot, int? Id)[]
        {
            ("Ekwipunek 1", p.Item0), ("Ekwipunek 2", p.Item1), ("Ekwipunek 3", p.Item2),
            ("Ekwipunek 4", p.Item3), ("Ekwipunek 5", p.Item4), ("Ekwipunek 6", p.Item5),
            ("Plecak 1", p.Backpack0), ("Plecak 2", p.Backpack1), ("Plecak 3", p.Backpack2),
            ("Neutralny", p.ItemNeutral), ("Ulepszenie neutralne", p.ItemNeutral2)
        };
        return new MatchPlayerBuildDto
        {
            Level = p.Level, HeroVariant = p.HeroVariant,
            HasPurchaseHistory = p.PurchaseLog is not null,
            HasAbilityUpgrades = p.AbilityUpgrades is not null,
            HasNeutralHistory = p.NeutralItemHistory is not null,
            Items = slots.Select(slot =>
            {
                var entry = slot.Id is > 0 ? catalog.ItemsById.GetValueOrDefault(slot.Id.Value) : null;
                return new MatchBuildItemDto { Slot = slot.Slot, ItemId = slot.Id, Name = entry?.Name, ImageUrl = Image(entry?.Image) };
            }).ToList(),
            Purchases = (p.PurchaseLog ?? []).Where(entry => entry is not null).Select(entry =>
            {
                var item = catalog.Items.GetValueOrDefault(entry.Key ?? "");
                return new MatchPurchaseDto { Key = entry.Key ?? "", Name = item?.Name,
                    ImageUrl = Image(item?.Image), TimeSeconds = entry.Time, Charges = entry.Charges };
            }).OrderBy(entry => entry.TimeSeconds).ToList(),
            AbilityUpgrades = (p.AbilityUpgrades ?? []).Select((id, index) =>
            {
                var key = catalog.AbilityIds.GetValueOrDefault(id.ToString(System.Globalization.CultureInfo.InvariantCulture));
                var ability = key is null ? null : catalog.Abilities.GetValueOrDefault(key);
                return new MatchAbilityUpgradeDto { AbilityId = id, Order = index + 1,
                    Name = ability?.Name, ImageUrl = Image(ability?.Image) };
            }).ToList(),
            NeutralHistory = (p.NeutralItemHistory ?? []).Where(entry => entry is not null).Select(entry => new MatchNeutralItemDto
            {
                TimeSeconds = entry.Time, ItemKey = entry.Item, EnhancementKey = entry.Enhancement,
                ItemName = catalog.Items.GetValueOrDefault(entry.Item ?? "")?.Name,
                EnhancementName = catalog.Items.GetValueOrDefault(entry.Enhancement ?? "")?.Name
            }).OrderBy(entry => entry.TimeSeconds).ToList()
        };
    }

    private static string? Image(string? path) => path?.StartsWith("/apps/dota2/", StringComparison.Ordinal) == true
        ? "https://cdn.cloudflare.steamstatic.com" + path : null;

    private sealed class BuildCatalog(Dictionary<string, CatalogEntry> items,
        Dictionary<string, CatalogEntry> abilities, Dictionary<string, string> abilityIds)
    {
        public Dictionary<string, CatalogEntry> Items { get; } = items;
        public Dictionary<int, CatalogEntry> ItemsById { get; } = items.Values.Where(x => x?.Id > 0)
            .GroupBy(x => x.Id!.Value).ToDictionary(group => group.Key, group => group.First());
        public Dictionary<string, CatalogEntry> Abilities { get; } = abilities;
        public Dictionary<string, string> AbilityIds { get; } = abilityIds;
    }

    private sealed class CatalogEntry
    {
        public int? Id { get; set; }
        [JsonPropertyName("dname")] public string? Name { get; set; }
        [JsonPropertyName("img")] public string? Image { get; set; }
    }

    private sealed partial class ParticipantResponse
    {
        public int? Level { get; set; }
        [JsonPropertyName("hero_variant")] public int? HeroVariant { get; set; }
        [JsonPropertyName("item_0")] public int? Item0 { get; set; }
        [JsonPropertyName("item_1")] public int? Item1 { get; set; }
        [JsonPropertyName("item_2")] public int? Item2 { get; set; }
        [JsonPropertyName("item_3")] public int? Item3 { get; set; }
        [JsonPropertyName("item_4")] public int? Item4 { get; set; }
        [JsonPropertyName("item_5")] public int? Item5 { get; set; }
        [JsonPropertyName("backpack_0")] public int? Backpack0 { get; set; }
        [JsonPropertyName("backpack_1")] public int? Backpack1 { get; set; }
        [JsonPropertyName("backpack_2")] public int? Backpack2 { get; set; }
        [JsonPropertyName("item_neutral")] public int? ItemNeutral { get; set; }
        [JsonPropertyName("item_neutral2")] public int? ItemNeutral2 { get; set; }
        [JsonPropertyName("ability_upgrades_arr")] public int[]? AbilityUpgrades { get; set; }
        [JsonPropertyName("purchase_log")] public PurchaseResponse[]? PurchaseLog { get; set; }
        [JsonPropertyName("neutral_item_history")] public NeutralResponse[]? NeutralItemHistory { get; set; }
    }

    private sealed class PurchaseResponse
    {
        public int? Time { get; set; }
        public string? Key { get; set; }
        public int? Charges { get; set; }
    }

    private sealed class NeutralResponse
    {
        public int? Time { get; set; }
        [JsonPropertyName("item_neutral")] public string? Item { get; set; }
        [JsonPropertyName("item_neutral_enhancement")] public string? Enhancement { get; set; }
    }
}
