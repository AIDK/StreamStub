using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using StreamStub.Worker.TwitchApi;
using StreamStub.Worker.TwitchAuth;

namespace StreamStub.Tests;

public class TwitchApiClientTests
{
    private const string Channel1 = """{ "broadcaster_id": "1", "broadcaster_login": "one", "broadcaster_name": "One", "followed_at": "2022-05-24T22:22:08Z" }""";
    private const string Channel2 = """{ "broadcaster_id": "2", "broadcaster_login": "two", "broadcaster_name": "Two", "followed_at": "2022-05-24T22:22:08Z" }""";
    private const string Channel3 = """{ "broadcaster_id": "3", "broadcaster_login": "three", "broadcaster_name": "Three", "followed_at": "2022-05-24T22:22:08Z" }""";

    private sealed class FakeTokens : IAccessTokenProvider
    {
        public Task<string> GetAccessTokenAsync(CancellationToken ct) => Task.FromResult("test-token");
        public Task<string> RefreshAccessTokenAsync(string rejectedToken, CancellationToken ct) => Task.FromResult("fresh-token");
    }

    private sealed class FakeHandler(HttpStatusCode status, params string[] bodies) : HttpMessageHandler
    {
        // How many requests get a 401 before the configured status applies.
        public int Rejections { get; set; }

        private readonly Queue<string> _bodies = new(bodies);

        public List<Uri> Uris { get; } = [];
        public List<string?> Authorizations { get; } = [];
        public List<string?> ClientIds { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uris.Add(request.RequestUri!);
            Authorizations.Add(request.Headers.Authorization?.ToString());
            ClientIds.Add(request.Headers.TryGetValues("Client-Id", out var values) ? values.Single() : null);

            if (Rejections-- > 0)
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));

            var response = new HttpResponseMessage(status)
            {
                Content = new StringContent(_bodies.Dequeue(), Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }

    private static TwitchApiClient CreateClient(FakeHandler handler) => new(
        new HttpClient(handler) { BaseAddress = new Uri("https://api.twitch.tv/helix/") },
        new FakeTokens(),
        Options.Create(new TwitchOptions { ClientId = "client" }));

    [Fact]
    public async Task Followed_channels_follows_the_cursor_until_the_last_page()
    {
        var handler = new FakeHandler(HttpStatusCode.OK,
            $$"""{ "total": 3, "data": [ {{Channel1}}, {{Channel2}} ], "pagination": { "cursor": "cur/1=" } }""",
            $$"""{ "total": 3, "data": [ {{Channel3}} ], "pagination": {} }""");

        var channels = await CreateClient(handler).GetFollowedChannelsAsync("42", CancellationToken.None);

        Assert.Equal(new[] { "one", "two", "three" }, channels.Select(c => c.BroadcasterLogin));
        Assert.Equal(2, handler.Uris.Count);
        Assert.Contains("user_id=42", handler.Uris[0].Query);
        Assert.Contains("first=100", handler.Uris[0].Query);
        Assert.DoesNotContain("after=", handler.Uris[0].Query);
        Assert.Contains("after=cur%2F1%3D", handler.Uris[1].Query);
    }

    [Fact]
    public async Task Followed_channels_makes_one_request_when_there_is_no_next_page()
    {
        var handler = new FakeHandler(HttpStatusCode.OK,
            $$"""{ "total": 1, "data": [ {{Channel1}} ], "pagination": {} }""");

        var channels = await CreateClient(handler).GetFollowedChannelsAsync("42", CancellationToken.None);

        Assert.Single(channels);
        Assert.Single(handler.Uris);
    }

    [Fact]
    public async Task Requests_carry_the_bearer_token_and_client_id()
    {
        var handler = new FakeHandler(HttpStatusCode.OK,
            """{ "data": [ { "id": "1", "login": "me", "display_name": "Me", "profile_image_url": "https://example.com/p.png" } ] }""");

        var user = await CreateClient(handler).GetCurrentUserAsync(CancellationToken.None);

        Assert.Equal("me", user.Login);
        Assert.Equal("Bearer test-token", handler.Authorizations.Single());
        Assert.Equal("client", handler.ClientIds.Single());
    }

    [Fact]
    public async Task A_rejected_request_throws_instead_of_returning_data()
    {
        const string Invalid = """{ "status": 401, "message": "Invalid OAuth token" }""";
        var handler = new FakeHandler(HttpStatusCode.Unauthorized, Invalid, Invalid);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateClient(handler).GetFollowedChannelsAsync("42", CancellationToken.None));

        Assert.Equal(2, handler.Uris.Count); // retried once, no more
    }

    [Fact]
    public async Task A_401_is_retried_once_with_a_refreshed_token()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, """{ "data": [], "pagination": {} }""") { Rejections = 1 };

        var streams = await CreateClient(handler).GetFollowedStreamsAsync("42", CancellationToken.None);

        Assert.Empty(streams);
        Assert.Equal(["Bearer test-token", "Bearer fresh-token"], handler.Authorizations);
        Assert.Equal(handler.Uris[0], handler.Uris[1]);
    }

    private static string Stream(string id, string login) => $$"""
        { "id": "{{id}}", "user_id": "u-{{id}}", "user_login": "{{login}}", "user_name": "{{login}}", "game_name": "Game",
          "title": "Title", "viewer_count": 5, "started_at": "2026-12-11T10:00:00Z", "thumbnail_url": "https://example.com/{width}x{height}.jpg" }
        """;

    [Fact]
    public async Task Followed_streams_combines_pages_and_follows_the_cursor()
    {
        var handler = new FakeHandler(HttpStatusCode.OK,
            $$"""{ "data": [ {{Stream("s1", "one")}}, {{Stream("s2", "two")}} ], "pagination": { "cursor": "next=" } }""",
            $$"""{ "data": [ {{Stream("s3", "three")}} ], "pagination": {} }""");

        var streams = await CreateClient(handler).GetFollowedStreamsAsync("42", CancellationToken.None);

        Assert.Equal(new[] { "one", "two", "three" }, streams.Select(s => s.UserLogin));
        Assert.Equal(2, handler.Uris.Count);
        Assert.Equal("/helix/streams/followed", handler.Uris[0].AbsolutePath);
        Assert.Contains("user_id=42", handler.Uris[0].Query);
        Assert.Contains("first=100", handler.Uris[0].Query);
        Assert.DoesNotContain("after=", handler.Uris[0].Query);
        Assert.Contains("after=next%3D", handler.Uris[1].Query);
    }

    [Fact]
    public async Task Followed_streams_stops_after_the_empty_page_that_follows_a_full_page()
    {
        var handler = new FakeHandler(HttpStatusCode.OK,
            $$"""{ "data": [ {{Stream("s1", "one")}} ], "pagination": { "cursor": "c1" } }""",
            """{ "data": [], "pagination": {} }""");

        var streams = await CreateClient(handler).GetFollowedStreamsAsync("42", CancellationToken.None);

        Assert.Single(streams);
        Assert.Equal(2, handler.Uris.Count);
    }

    [Fact]
    public async Task Followed_streams_returns_each_stream_once_when_pages_overlap()
    {
        var handler = new FakeHandler(HttpStatusCode.OK,
            $$"""{ "data": [ {{Stream("s1", "one")}}, {{Stream("s2", "two")}} ], "pagination": { "cursor": "c1" } }""",
            $$"""{ "data": [ {{Stream("s2", "two")}}, {{Stream("s3", "three")}} ], "pagination": {} }""");

        var streams = await CreateClient(handler).GetFollowedStreamsAsync("42", CancellationToken.None);

        Assert.Equal(new[] { "s1", "s2", "s3" }, streams.Select(s => s.Id));
    }

    [Fact]
    public async Task A_live_channel_is_found_by_its_login()
    {
        var handler = new FakeHandler(HttpStatusCode.OK,
            $$"""{ "data": [ {{Stream("s1", "ninja")}} ], "pagination": {} }""");

        var stream = await CreateClient(handler).GetStreamByLoginAsync("ninja", CancellationToken.None);

        Assert.Equal("ninja", stream!.UserLogin);
        var uri = Assert.Single(handler.Uris);
        Assert.Equal("/helix/streams", uri.AbsolutePath);
        Assert.Contains("user_login=ninja", uri.Query);
        Assert.Contains("first=1", uri.Query);
    }

    [Fact]
    public async Task A_channel_that_is_not_live_gives_null()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, """{ "data": [], "pagination": {} }""");

        var stream = await CreateClient(handler).GetStreamByLoginAsync("ninja", CancellationToken.None);

        Assert.Null(stream);
    }

    [Fact]
    public async Task The_login_is_escaped_in_the_query()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, """{ "data": [], "pagination": {} }""");

        await CreateClient(handler).GetStreamByLoginAsync("a&b=c", CancellationToken.None);

        Assert.Contains("user_login=a%26b%3Dc", Assert.Single(handler.Uris).Query);
    }

    [Fact]
    public async Task Followed_streams_is_empty_when_nobody_is_live()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, """{ "data": [], "pagination": {} }""");

        var streams = await CreateClient(handler).GetFollowedStreamsAsync("42", CancellationToken.None);

        Assert.Empty(streams);
        Assert.Single(handler.Uris);
    }

    [Fact]
    public async Task Users_are_requested_in_batches_of_100_without_duplicates()
    {
        const string Empty = """{ "data": [] }""";
        var handler = new FakeHandler(HttpStatusCode.OK, Empty, Empty);
        var ids = Enumerable.Range(1, 120).Select(i => i.ToString()).Append("1");

        await CreateClient(handler).GetUsersAsync(ids, CancellationToken.None);

        Assert.Equal(2, handler.Uris.Count);
        Assert.Equal(100, handler.Uris[0].Query.Split('&').Length);
        Assert.Equal(20, handler.Uris[1].Query.Split('&').Length);
    }
}
