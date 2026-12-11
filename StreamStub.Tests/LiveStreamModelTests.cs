using System.Text.Json;
using StreamStub.Worker.TwitchApi;

namespace StreamStub.Tests;

public class LiveStreamModelTests
{
    // Same defaults HttpContent.ReadFromJsonAsync uses
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Maps_the_documented_followed_streams_example()
    {
        const string json = """
        {
          "data": [
            {
              "id": "42170724654",
              "user_id": "132954738",
              "user_login": "aws",
              "user_name": "AWS",
              "game_id": "417752",
              "game_name": "Talk Shows & Podcasts",
              "type": "live",
              "title": "AWS Howdy Partner! Y'all welcome ExtraHop to the show!",
              "viewer_count": 20,
              "started_at": "2021-03-31T20:57:26Z",
              "language": "en",
              "thumbnail_url": "https://static-cdn.jtvnw.net/previews-ttv/live_user_aws-{width}x{height}.jpg",
              "tag_ids": [],
              "tags": ["English"]
            }
          ],
          "pagination": { "cursor": "abc" }
        }
        """;

        var response = JsonSerializer.Deserialize<StreamsResponse>(json, Options);

        Assert.NotNull(response);
        var stream = Assert.Single(response.Data);
        Assert.Equal("42170724654", stream.Id);
        Assert.Equal("132954738", stream.UserId);
        Assert.Equal("aws", stream.UserLogin);
        Assert.Equal("AWS", stream.UserName);
        Assert.Equal("Talk Shows & Podcasts", stream.GameName);
        Assert.Equal("AWS Howdy Partner! Y'all welcome ExtraHop to the show!", stream.Title);
        Assert.Equal(20, stream.ViewerCount);
        Assert.Equal(new DateTimeOffset(2021, 3, 31, 20, 57, 26, TimeSpan.Zero), stream.StartedAt);
        Assert.Equal("https://static-cdn.jtvnw.net/previews-ttv/live_user_aws-{width}x{height}.jpg", stream.ThumbnailUrl);
        Assert.Equal("abc", response.Pagination?.Cursor);
    }

    [Fact]
    public void Empty_category_and_title_stay_empty_strings_and_null_tags_are_ignored()
    {
        const string json = """
        {
          "data": [
            {
              "id": "1", "user_id": "2", "user_login": "someone", "user_name": "Someone",
              "game_id": "", "game_name": "", "type": "live", "title": "",
              "viewer_count": 0, "started_at": "2026-12-11T10:00:00Z", "language": "en",
              "thumbnail_url": "https://example.com/t-{width}x{height}.jpg",
              "tag_ids": [], "tags": null, "is_mature": false
            }
          ],
          "pagination": {}
        }
        """;

        var response = JsonSerializer.Deserialize<StreamsResponse>(json, Options);

        var stream = Assert.Single(response!.Data);
        Assert.Equal("", stream.GameName);
        Assert.Equal("", stream.Title);
        Assert.Null(response.Pagination?.Cursor);
    }

    [Fact]
    public void Nobody_live_is_an_empty_list()
    {
        const string json = """{ "data": [], "pagination": {} }""";

        var response = JsonSerializer.Deserialize<StreamsResponse>(json, Options);

        Assert.NotNull(response);
        Assert.Empty(response.Data);
    }
}
