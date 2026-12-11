using StreamStub.Worker.TwitchAuth;

namespace StreamStub.Tests;

public class TokenDeciderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);

    private static StoredToken TokenExpiringAfter(int seconds) => new()
    {
        AccessToken = "access",
        RefreshToken = "refresh",
        Scopes = ["user:read:follows"],
        ExpiresAtUtc = Now.AddSeconds(seconds)
    };

    [Fact]
    public void No_stored_token_means_login()
    {
        Assert.Equal(TokenAction.Login, TokenDecider.Decide(null, FiveMinutes, Now));
    }

    [Theory]
    [InlineData(3600, TokenAction.UseStored)]
    [InlineData(301, TokenAction.UseStored)]
    [InlineData(300, TokenAction.Refresh)]
    [InlineData(60, TokenAction.Refresh)]
    [InlineData(-3600, TokenAction.Refresh)]
    public void Stored_token_is_used_or_refreshed_by_time_left(int secondsUntilExpiry, TokenAction expected)
    {
        var token = TokenExpiringAfter(secondsUntilExpiry);

        Assert.Equal(expected, TokenDecider.Decide(token, FiveMinutes, Now));
    }
}
