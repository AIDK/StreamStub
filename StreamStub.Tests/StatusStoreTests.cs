using StreamStub.Worker.Notifications;
using StreamStub.Worker.TwitchApi;
using StreamStub.Worker.Web;

namespace StreamStub.Tests;

public class StatusStoreTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static StatusStore NewStore() => new(TimeSpan.FromSeconds(60), true, "Printer", T0);

    private static LiveStream Stream(string id, string login, int viewers = 1) => new()
    {
        Id = id, UserId = "u" + id, UserLogin = login, UserName = login.ToUpperInvariant(), GameName = "Game",
        Title = "Title", ViewerCount = viewers, StartedAt = T0,
    };

    private static FollowedChannel Followed(string id, string login) =>
        new() { BroadcasterId = "u" + id, BroadcasterLogin = login, BroadcasterName = login.ToUpperInvariant() };

    [Fact]
    public void Before_the_first_poll_the_state_is_starting()
    {
        var snapshot = NewStore().Snapshot();

        Assert.Equal("starting", snapshot.State);
        Assert.False(snapshot.FollowedLoaded);
        Assert.Empty(snapshot.Channels);
    }

    [Fact]
    public void Failures_are_counted_and_a_success_resets_them()
    {
        var store = NewStore();

        store.RecordPollFailure(T0, "boom");
        store.RecordPollFailure(T0.AddMinutes(1), "boom again");
        var failing = store.Snapshot();

        store.RecordPollSuccess(T0.AddMinutes(2), []);
        var recovered = store.Snapshot();

        Assert.Equal("error", failing.State);
        Assert.Equal(2, failing.ConsecutiveFailures);
        Assert.Equal("boom again", failing.LastError);
        Assert.Equal("online", recovered.State);
        Assert.Equal(0, recovered.ConsecutiveFailures);
        Assert.Null(recovered.LastError);
        Assert.Equal(T0.AddMinutes(2), recovered.LastSuccessAt);
    }

    [Fact]
    public void A_failed_poll_keeps_the_last_known_live_channels()
    {
        var store = NewStore();
        store.RecordPollSuccess(T0, [Stream("1", "alice")]);

        store.RecordPollFailure(T0.AddMinutes(1), "boom");

        Assert.Equal(1, store.Snapshot().LiveCount);
    }

    [Fact]
    public void Live_channels_sort_first_by_viewers_then_offline_by_name()
    {
        var store = NewStore();
        store.SetFollowed([Followed("1", "zed"), Followed("2", "amy"), Followed("3", "bob"), Followed("4", "cat")], null);
        store.RecordPollSuccess(T0, [Stream("3", "bob", 10), Stream("4", "cat", 500)]);

        var logins = store.Snapshot().Channels.Select(c => c.Login).ToArray();

        Assert.Equal(["cat", "bob", "amy", "zed"], logins);
    }

    [Fact]
    public void A_live_channel_missing_from_the_follow_list_is_still_shown()
    {
        var store = NewStore();
        store.SetFollowed([Followed("1", "alice")], null);
        store.RecordPollSuccess(T0, [Stream("9", "newfollow")]);

        var snapshot = store.Snapshot();

        Assert.Equal(2, snapshot.Channels.Count);
        Assert.Contains(snapshot.Channels, c => c.Login == "newfollow" && c.Live);
    }

    [Fact]
    public void An_announcement_is_recorded_on_the_feed_and_the_channel()
    {
        var store = NewStore();
        store.SetFollowed([Followed("1", "alice")], null);
        store.RecordPollSuccess(T0, [Stream("1", "alice")]);

        store.RecordAnnouncement(Stream("1", "alice"), T0.AddSeconds(5));

        var snapshot = store.Snapshot();
        Assert.Equal(1, snapshot.SlipsAnnounced);
        Assert.Equal("alice", snapshot.Events.Single().Login);
        Assert.Equal("https://twitch.tv/alice", snapshot.Events.Single().Url);
        Assert.Equal(T0.AddSeconds(5), snapshot.Channels.Single().LastSlipAt);
    }

    [Fact]
    public void The_feed_is_newest_first_and_capped()
    {
        var store = NewStore();

        for (var i = 0; i < StatusStore.MaxEvents + 5; i++)
            store.RecordAnnouncement(Stream(i.ToString(), "s" + i), T0.AddSeconds(i));

        var snapshot = store.Snapshot();
        Assert.Equal(StatusStore.MaxEvents, snapshot.Events.Count);
        Assert.Equal("s" + (StatusStore.MaxEvents + 4), snapshot.Events[0].Login);
        Assert.Equal(StatusStore.MaxEvents + 5, snapshot.SlipsAnnounced);
    }

    [Fact]
    public void Avatars_are_matched_by_user_id_and_kept_when_a_later_lookup_fails()
    {
        var store = NewStore();
        store.SetFollowed([Followed("1", "alice")], new Dictionary<string, string> { ["u1"] = "https://img/a.png" });

        store.SetFollowed([Followed("1", "alice")], null);

        Assert.Equal("https://img/a.png", store.Snapshot().Channels.Single().AvatarUrl);
    }

    [Fact]
    public async Task Waiting_completes_when_something_changes_and_not_before()
    {
        var store = NewStore();
        var seen = store.Version;

        var wait = store.WaitForChangeAsync(seen, CancellationToken.None);
        Assert.False(wait.IsCompleted);

        store.RecordPollFailure(T0, "boom");

        await wait.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True((await Record.ExceptionAsync(() => store.WaitForChangeAsync(seen, CancellationToken.None))) is null,
            "an already-stale version completes straight away");
    }

    [Fact]
    public async Task Waiting_honours_cancellation()
    {
        var store = NewStore();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.WaitForChangeAsync(store.Version, cts.Token));
    }

    [Fact]
    public async Task The_web_sink_puts_the_announcement_in_the_store()
    {
        var store = NewStore();

        await new WebFeedSink(store).NotifyAsync(Stream("1", "alice"), CancellationToken.None);

        Assert.Equal("alice", store.Snapshot().Events.Single().Login);
    }

    [Fact]
    public void A_setup_error_is_shown_as_its_own_state()
    {
        var store = NewStore();

        store.RecordSetupError("Client ID is missing");

        Assert.Equal("setup", store.Snapshot().State);
        Assert.Equal("Client ID is missing", store.Snapshot().LastError);
    }
}
