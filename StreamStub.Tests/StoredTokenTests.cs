using StreamStub.Worker.TwitchAuth;

namespace StreamStub.Tests;

public class StoredTokenTests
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

    [Theory]
    [InlineData(3600, false)]
    [InlineData(301, false)]
    [InlineData(300, true)]
    [InlineData(240, true)]
    [InlineData(-60, true)]
    public void ExpiresWithin_five_minute_window(int secondsUntilExpiry, bool expected)
    {
        var token = TokenExpiringAfter(secondsUntilExpiry);

        Assert.Equal(expected, token.ExpiresWithin(FiveMinutes, Now));
    }

    [Fact]
    public void From_sets_expiry_to_now_plus_expires_in()
    {
        var response = new TokenResponse
        {
            AccessToken = "a",
            RefreshToken = "r",
            ExpiresIn = 14400,
            Scope = ["user:read:follows"],
            TokenType = "bearer"
        };

        var token = StoredToken.From(response, Now);

        Assert.Equal(new DateTimeOffset(2026, 12, 9, 14, 0, 0, TimeSpan.Zero), token.ExpiresAtUtc);
    }

    [Fact]
    public void From_copies_tokens_and_scopes()
    {
        var response = new TokenResponse
        {
            AccessToken = "new-access",
            RefreshToken = "new-refresh",
            ExpiresIn = 100,
            Scope = ["user:read:follows", "other"],
            TokenType = "bearer"
        };

        var token = StoredToken.From(response, Now);

        Assert.Equal("new-access", token.AccessToken);
        Assert.Equal("new-refresh", token.RefreshToken);
        Assert.Equal(new[] { "user:read:follows", "other" }, token.Scopes);
    }
}
