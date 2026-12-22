using System.Globalization;

namespace DotaStats.Application.Player;

public static class SteamId
{
    private const ulong BaseId = 76561197960265728;

    public static string? FromAccountId(long? accountId)
    {
        return accountId is > 0 and < uint.MaxValue
            ? (BaseId + (ulong)accountId.Value).ToString(CultureInfo.InvariantCulture)
            : null;
    }

    public static bool TryGetAccountId(string? steamId, out long accountId)
    {
        accountId = 0;
        if (steamId is not { Length: 17 }
            || !ulong.TryParse(steamId, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            || value <= BaseId || value >= BaseId + uint.MaxValue)
            return false;

        accountId = (long)(value - BaseId);
        return true;
    }
}

