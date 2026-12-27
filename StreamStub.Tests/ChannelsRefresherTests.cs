using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StreamStub.Worker.TwitchApi;
using StreamStub.Worker.TwitchAuth;
using StreamStub.Worker.Web;

namespace StreamStub.Tests;

public class ChannelsRefresherTests
{
    private const string UserJson = """{ "data": [ { "id": "1", "login": "me", "display_name": "Me", "profile_image_url": "https://example.com/p.png" } ] }""";
    private const string FollowedJson = """{ "total": 2, "data": [ { "broadcaster_id": "10", "broadcaster_login": "alice", "broadcaster_name": "Alice", "followed_at": "2022-05-24T22:22:08Z" }, { "broadcaster_id": "11", "broadcaster_login": "bob", "broadcaster_name": "Bob", "followed_at": "2022-05-24T22:22:08Z" } ], "pagination": {} }""";
    private const string AvatarsJson = """{ "data": [ { "id": "10", "login": "alice", "display_name": "Alice", "profile_image_url": "https://img/alice.png" } ] }""";

    private sealed class FakeTokens : IAccessTokenProvider
    {
        public Task<string> GetAccessTokenAsync(CancellationToken ct) => Task.FromResult("t");
        public Task<string> RefreshAccessTokenAsync(string rejectedToken, CancellationToken ct) => Task.FromResult("fresh-token");
    }

    private sealed class ScriptedHandler(params Func<HttpResponseMessage>[] steps) : HttpMessageHandler
    {
        private readonly Queue<Func<HttpResponseMessage>> _steps = new(steps);
        public List<Uri> Uris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uris.Add(request.RequestUri!);
            return Task.FromResult(_steps.Dequeue()());
        }
    }

    private static Func<HttpResponseMessage> Ok(string body) =>
        () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static Func<HttpResponseMessage> Fails() => () => throw new HttpRequestException("network down");

    private static (ChannelsRefresher Refresher, StatusStore Store, ScriptedHandler Handler) Create(params Func<HttpResponseMessage>[] steps)
    {
        var handler = new ScriptedHandler(steps);
        var client = new TwitchApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("https://api.twitch.tv/helix/") },
            new FakeTokens(),
            Options.Create(new TwitchOptions { ClientId = "client" }));
        var store = new StatusStore(TimeSpan.FromSeconds(60), false, null);

        return (new ChannelsRefresher(NullLogger<ChannelsRefresher>.Instance, client, store), store, handler);
    }

    [Fact]
    public async Task A_refresh_loads_the_followed_channels_and_their_avatars()
    {
        var (refresher, store, handler) = Create(Ok(UserJson), Ok(FollowedJson), Ok(AvatarsJson));

        var ok = await refresher.RefreshOnceAsync(CancellationToken.None);

        Assert.True(ok);
        var snapshot = store.Snapshot();
        Assert.True(snapshot.FollowedLoaded);
        Assert.Equal(2, snapshot.FollowedCount);
        Assert.Equal("https://img/alice.png", snapshot.Channels.Single(c => c.Login == "alice").AvatarUrl);
        Assert.Null(snapshot.Channels.Single(c => c.Login == "bob").AvatarUrl);
        Assert.Contains("id=10", handler.Uris[2].Query);
        Assert.Contains("id=11", handler.Uris[2].Query);
    }

    [Fact]
    public async Task A_failed_avatar_lookup_still_shows_the_channels()
    {
        var (refresher, store, _) = Create(Ok(UserJson), Ok(FollowedJson), Fails());

        var ok = await refresher.RefreshOnceAsync(CancellationToken.None);

        Assert.True(ok);
        Assert.Equal(2, store.Snapshot().FollowedCount);
    }

    [Fact]
    public async Task A_failed_follow_lookup_reports_failure_and_leaves_the_store_alone()
    {
        var (refresher, store, _) = Create(Ok(UserJson), Fails());

        var ok = await refresher.RefreshOnceAsync(CancellationToken.None);

        Assert.False(ok);
        Assert.False(store.Snapshot().FollowedLoaded);
    }

    [Fact]
    public async Task A_real_shutdown_still_propagates()
    {
        var (refresher, _, _) = Create(() => throw new OperationCanceledException());
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => refresher.RefreshOnceAsync(cts.Token));
    }
}
