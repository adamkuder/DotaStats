namespace DotaStats.Application.Synchronization;

// Scoped to one request. Only explicit refresh actions bypass saved data.
public class DataRefreshContext
{
    public bool ForceRefresh { get; set; }
}
