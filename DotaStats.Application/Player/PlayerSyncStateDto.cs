namespace DotaStats.Application.Player;

public class PlayerSyncStateDto
{
    public long AccountId { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
    public DateTimeOffset? LastSuccessfulSyncAt { get; set; }
    public DateTimeOffset? NextSyncAt { get; set; }
    public int? BackfillOffset { get; set; }
    public required string Status { get; set; }
    public string? LastError { get; set; }
}
