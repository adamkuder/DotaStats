namespace DotaStats.Application.Player;

public static class SteamAvatar
{
    public const int MaxUrlLength = 512;

    public static IReadOnlyList<string> Hosts { get; } = Array.AsReadOnly(new[]
    {
        "avatars.steamstatic.com",
        "avatars.akamai.steamstatic.com",
        "avatars.cloudflare.steamstatic.com",
        "avatars.fastly.steamstatic.com",
        "steamcdn-a.akamaihd.net"
    });

    public static string? GetUrl(string? value)
    {
        if (value is not { Length: > 0 and <= MaxUrlLength }
            || !Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length != 0
            || !Hosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase))
            return null;

        return uri.AbsoluteUri;
    }
}
