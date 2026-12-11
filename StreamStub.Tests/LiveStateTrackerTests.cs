using StreamStub.Worker.Tracking;
using StreamStub.Worker.TwitchApi;

namespace StreamStub.Tests;

public class LiveStateTrackerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(30);

    private static LiveStream Live(string id, string userId) => new()
    {
        Id = id,
        UserId = userId,
        UserLogin = $"login-{userId}",
        UserName = $"User {userId}",
        GameName = "Game",
        Title = "Title",
        StartedAt = T0
    };

    private static LiveStateTracker Baselined()
    {
        var tracker = new LiveStateTracker(Cooldown);
        tracker.Update([], T0);
        return tracker;
    }

    [Fact]
    public void First_poll_announces_nothing_even_when_people_are_live()
    {
        var tracker = new LiveStateTracker(Cooldown);

        var announced = tracker.Update([Live("s1", "u1"), Live("s2", "u2")], T0);

        Assert.Empty(announced);
    }

    [Fact]
    public void Stream_that_appears_after_the_baseline_is_announced()
    {
        var tracker = Baselined();

        var announced = tracker.Update([Live("s1", "u1")], T0.AddMinutes(1));

        Assert.Equal(new[] { "s1" }, announced.Select(s => s.Id));
    }

    [Fact]
    public void Two_new_streams_in_one_poll_are_both_announced_in_order()
    {
        var tracker = Baselined();

        var announced = tracker.Update([Live("s1", "u1"), Live("s2", "u2")], T0.AddMinutes(1));

        Assert.Equal(new[] { "s1", "s2" }, announced.Select(s => s.Id));
    }

    [Fact]
    public void Stream_that_stays_live_is_announced_only_once()
    {
        var tracker = Baselined();
        tracker.Update([Live("s1", "u1")], T0.AddMinutes(1));

        var second = tracker.Update([Live("s1", "u1")], T0.AddMinutes(2));
        var third = tracker.Update([Live("s1", "u1")], T0.AddMinutes(3));

        Assert.Empty(second);
        Assert.Empty(third);
    }

    [Fact]
    public void Streams_already_live_at_the_baseline_are_never_announced_while_they_continue()
    {
        var tracker = new LiveStateTracker(Cooldown);
        tracker.Update([Live("s1", "u1")], T0);

        var announced = tracker.Update([Live("s1", "u1")], T0.AddMinutes(1));

        Assert.Empty(announced);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(29, false)]
    [InlineData(30, true)]
    [InlineData(31, true)]
    public void Returning_streamer_with_a_new_stream_id_is_announced_only_after_the_cooldown(int minutesSinceLastSeenLive, bool expected)
    {
        var tracker = Baselined();
        tracker.Update([Live("s1", "u1")], T0.AddMinutes(1));
        tracker.Update([Live("s1", "u1")], T0.AddMinutes(2));

        var announced = tracker.Update([Live("s2", "u1")], T0.AddMinutes(2 + minutesSinceLastSeenLive));

        Assert.Equal(expected, announced.Count == 1);
    }

    [Fact]
    public void Cooldown_is_per_streamer()
    {
        var tracker = Baselined();
        tracker.Update([Live("s1", "u1")], T0.AddMinutes(1));
        tracker.Update([], T0.AddMinutes(2));

        var announced = tracker.Update([Live("s2", "u1"), Live("s3", "u2")], T0.AddMinutes(3));

        Assert.Equal(new[] { "s3" }, announced.Select(s => s.Id));
    }

    [Fact]
    public void Long_stream_with_a_blip_is_not_announced_again_hours_after_the_first_slip()
    {
        var tracker = Baselined();
        tracker.Update([Live("s1", "u1")], T0.AddMinutes(1));

        for (var minute = 2; minute <= 600; minute++)
            tracker.Update([Live("s1", "u1")], T0.AddMinutes(minute));

        tracker.Update([], T0.AddMinutes(601));
        var announced = tracker.Update([Live("s2", "u1")], T0.AddMinutes(602));

        Assert.Empty(announced);
    }

    [Fact]
    public void Nobody_live_after_the_baseline_announces_nothing()
    {
        var tracker = Baselined();

        Assert.Empty(tracker.Update([], T0.AddMinutes(1)));
    }
}
