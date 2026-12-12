using StreamStub.Worker.TwitchApi;

namespace StreamStub.Tests;

public class TwitchLoginTests
{
    [Theory]
    [InlineData("ninja", "ninja")]
    [InlineData("  Ninja  ", "ninja")]
    [InlineData("some_streamer_99", "some_streamer_99")]
    [InlineData("https://www.twitch.tv/Ninja", "ninja")]
    [InlineData("https://twitch.tv/ninja", "ninja")]
    [InlineData("http://twitch.tv/ninja", "ninja")]
    [InlineData("twitch.tv/ninja", "ninja")]
    [InlineData("www.twitch.tv/ninja", "ninja")]
    [InlineData("https://m.twitch.tv/ninja?sr=a", "ninja")]
    [InlineData("https://twitch.tv/ninja/", "ninja")]
    [InlineData("https://twitch.tv/ninja/videos", "ninja")]
    public void A_login_or_twitch_link_gives_the_lower_case_login(string input, string expected)
    {
        Assert.True(TwitchLogin.TryParse(input, out var login));
        Assert.Equal(expected, login);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("https://twitch.tv/")]
    [InlineData("https://example.com/ninja")]
    [InlineData("https://twitch.tv.evil.example/ninja")]
    [InlineData("https://evil.example/twitch.tv/ninja")]
    [InlineData("ninja.tv")]
    [InlineData("two words")]
    [InlineData("abcdefghijklmnopqrstuvwxyz")]
    [InlineData("bad-name")]
    [InlineData("name&user_id=1")]
    public void Anything_else_is_rejected(string? input)
    {
        Assert.False(TwitchLogin.TryParse(input, out var login));
        Assert.Equal("", login);
    }
}
