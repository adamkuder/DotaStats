using DotaStats.Application.Player;

namespace DotaStats.Application.Tests;

public class SteamIdTests
{
    [Theory]
    [InlineData("76561198859930573", 899664845)]
    [InlineData("76561197960265729", 1)]
    [InlineData("76561202255233022", 4294967294)]
    public void ValidIdsConvertInBothDirections(string steamId, long accountId)
    {
        Assert.True(SteamId.TryGetAccountId(steamId, out var actual));
        Assert.Equal(accountId, actual);
        Assert.Equal(steamId, SteamId.FromAccountId(accountId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("899664845")]
    [InlineData("076561198859930573")]
    [InlineData("7656119885993057 ")]
    [InlineData("76561198859930573\0")]
    [InlineData("76561197960265728")]
    [InlineData("76561202255233023")]
    [InlineData("18446744073709551616")]
    public void InvalidOrAnonymousIdsAreRejected(string? steamId)
    {
        Assert.False(SteamId.TryGetAccountId(steamId, out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(4294967295L)]
    public void InvalidAccountsDoNotGenerateProfileLinks(long? accountId)
    {
        Assert.Null(SteamId.FromAccountId(accountId));
    }
}
