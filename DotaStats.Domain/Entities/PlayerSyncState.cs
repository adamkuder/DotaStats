namespace DotaStats.Domain.Entities;

public class PlayerSyncState
{
    public long AccountId { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
    public DateTimeOffset? LastSuccessfulSyncAt { get; set; }
    public DateTimeOffset? NextSyncAt { get; set; }
    public int? BackfillOffset { get; set; }
    public required string Status { get; set; }
    public string? LastError { get; set; }
    public Player Player { get; set; } = null!;
}
