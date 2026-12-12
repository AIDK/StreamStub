using StreamStub.Worker.Printing;
using StreamStub.Worker.TwitchApi;

namespace StreamStub.Tests;

public class SlipTests
{
    private static readonly DateTimeOffset Started = new(2026, 3, 14, 18, 30, 0, TimeSpan.Zero);

    private static LiveStream Stream() => new()
    {
        Id = "1",
        UserId = "42",
        UserLogin = "some_streamer",
        UserName = "Some Streamer",
        GameName = "Elden Ring",
        Title = "Title",
        StartedAt = Started
    };

    [Fact]
    public void From_uses_the_display_name_not_the_login()
    {
        var slip = Slip.From(Stream());

        Assert.Equal("Some Streamer", slip.StreamerName);
    }

    [Fact]
    public void From_builds_the_stream_url_from_the_login()
    {
        var slip = Slip.From(Stream());

        Assert.Equal("https://twitch.tv/some_streamer", slip.Url);
    }

    [Fact]
    public void The_login_is_the_last_part_of_the_url()
    {
        var slip = Slip.From(Stream());

        Assert.Equal("some_streamer", slip.Login);
    }

    [Fact]
    public void From_carries_the_game_name()
    {
        var slip = Slip.From(Stream());

        Assert.Equal("Elden Ring", slip.GameName);
    }

    [Fact]
    public void From_keeps_the_start_time_unchanged()
    {
        var slip = Slip.From(Stream());

        Assert.Equal(Started, slip.StartedAt);
        Assert.Equal(TimeSpan.Zero, slip.StartedAt.Offset);
    }
}
