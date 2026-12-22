using DotaStats.Application.Player;

namespace DotaStats.Application.Tests;

public class SteamAvatarTests
{
    [Theory]
    [InlineData("https://avatars.steamstatic.com/avatar.jpg")]
    [InlineData("https://avatars.akamai.steamstatic.com/avatar.jpg")]
    public void SteamHttpsUrlsAreAccepted(string value)
    {
        Assert.Equal(value, SteamAvatar.GetUrl(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("/avatar.jpg")]
    [InlineData("http://avatars.steamstatic.com/avatar.jpg")]
    [InlineData("https://avatars.steamstatic.com.example.org/avatar.jpg")]
    [InlineData("https://test@avatars.steamstatic.com/avatar.jpg")]
    [InlineData("https://avatars.steamstatic.com:8080/avatar.jpg")]
    public void OtherOriginsAndCredentialsAreRejected(string? value)
    {
        Assert.Null(SteamAvatar.GetUrl(value));
    }
}
