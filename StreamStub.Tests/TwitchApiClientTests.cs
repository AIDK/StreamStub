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
    }

    private sealed class FakeHandler(HttpStatusCode status, params string[] bodies) : HttpMessageHandler
    {
        private readonly Queue<string> _bodies = new(bodies);

        public List<Uri> Uris { get; } = [];
        public List<string?> Authorizations { get; } = [];
        public List<string?> ClientIds { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uris.Add(request.RequestUri!);
            Authorizations.Add(request.Headers.Authorization?.ToString());
            ClientIds.Add(request.Headers.TryGetValues("Client-Id", out var values) ? values.Single() : null);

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
        var handler = new FakeHandler(HttpStatusCode.Unauthorized, """{ "status": 401, "message": "Invalid OAuth token" }""");

        await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateClient(handler).GetFollowedChannelsAsync("42", CancellationToken.None));
    }
}
