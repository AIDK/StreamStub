using System.Text.Json;
using StreamStub.Worker.TwitchApi;

namespace StreamStub.Tests;

public class TwitchApiModelsTests
{
    // Same defaults HttpContent.ReadFromJsonAsync uses
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Users_maps_the_documented_example_and_ignores_unknown_fields()
    {
        const string json = """
        {
          "data": [
            {
              "id": "141981764",
              "login": "twitchdev",
              "display_name": "TwitchDev",
              "type": "",
              "broadcaster_type": "partner",
              "description": "Supporting third-party developers",
              "profile_image_url": "https://example.com/profile.png",
              "offline_image_url": "https://example.com/offline.png",
              "view_count": 0,
              "email": "not-real@email.com",
              "created_at": "2016-12-14T20:32:28Z"
            }
          ]
        }
        """;

        var response = JsonSerializer.Deserialize<UsersResponse>(json, Options);

        Assert.NotNull(response);
        var user = Assert.Single(response.Data);
        Assert.Equal("141981764", user.Id);
        Assert.Equal("twitchdev", user.Login);
        Assert.Equal("TwitchDev", user.DisplayName);
        Assert.Equal("https://example.com/profile.png", user.ProfileImageUrl);
    }

    [Fact]
    public void Users_parse_when_offline_image_url_is_absent()
    {
        const string json = """
        { "data": [ { "id": "1", "login": "a", "display_name": "A", "profile_image_url": "https://example.com/p.png" } ] }
        """;

        var response = JsonSerializer.Deserialize<UsersResponse>(json, Options);

        Assert.Equal("1", Assert.Single(response!.Data).Id);
    }

    [Fact]
    public void FollowedChannels_maps_items_and_cursor()
    {
        const string json = """
        {
          "total": 2,
          "data": [
            { "broadcaster_id": "111", "broadcaster_login": "first", "broadcaster_name": "First", "followed_at": "2022-05-24T22:22:08Z" },
            { "broadcaster_id": "222", "broadcaster_login": "second", "broadcaster_name": "Second", "followed_at": "2023-01-02T03:04:05Z" }
          ],
          "pagination": { "cursor": "abc123" }
        }
        """;

        var response = JsonSerializer.Deserialize<FollowedChannelsResponse>(json, Options);

        Assert.NotNull(response);
        Assert.Equal(2, response.Data.Length);
        Assert.Equal("111", response.Data[0].BroadcasterId);
        Assert.Equal("first", response.Data[0].BroadcasterLogin);
        Assert.Equal("First", response.Data[0].BroadcasterName);
        Assert.Equal(new DateTimeOffset(2022, 5, 24, 22, 22, 8, TimeSpan.Zero), response.Data[0].FollowedAt);
        Assert.Equal("abc123", response.Pagination?.Cursor);
    }

    [Fact]
    public void FollowedChannels_last_page_has_empty_pagination_object()
    {
        const string json = """
        {
          "total": 1,
          "data": [ { "broadcaster_id": "111", "broadcaster_login": "first", "broadcaster_name": "First", "followed_at": "2022-05-24T22:22:08Z" } ],
          "pagination": {}
        }
        """;

        var response = JsonSerializer.Deserialize<FollowedChannelsResponse>(json, Options);

        Assert.NotNull(response?.Pagination);
        Assert.Null(response.Pagination.Cursor);
    }

    [Fact]
    public void FollowedChannels_parse_with_no_pagination_at_all()
    {
        const string json = """{ "total": 0, "data": [] }""";

        var response = JsonSerializer.Deserialize<FollowedChannelsResponse>(json, Options);

        Assert.NotNull(response);
        Assert.Empty(response.Data);
        Assert.Null(response.Pagination);
    }
}
