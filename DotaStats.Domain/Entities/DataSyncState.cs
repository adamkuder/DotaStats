namespace DotaStats.Domain.Entities;

public class DataSyncState
{
    public required string ResourceKey { get; set; }
    public DateTimeOffset FetchedAt { get; set; }
    // Exact membership of a fetched collection, including an empty result.
    public List<long> ItemIds { get; set; } = [];
}
