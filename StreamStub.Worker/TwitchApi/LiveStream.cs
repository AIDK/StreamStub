using System.Text.Json.Serialization;

namespace StreamStub.Worker.TwitchApi;

public sealed class LiveStream
{
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    [JsonPropertyName("user_id")]
    public required string UserId { get; set; }

    [JsonPropertyName("user_login")]
    public required string UserLogin { get; set; }

    [JsonPropertyName("user_name")]
    public required string UserName { get; set; }

    [JsonPropertyName("game_name")]
    public required string GameName { get; set; }

    [JsonPropertyName("title")]
    public required string Title { get; set; }

    [JsonPropertyName("viewer_count")]
    public int ViewerCount { get; set; }

    [JsonPropertyName("started_at")]
    public required DateTimeOffset StartedAt { get; set; }

    [JsonPropertyName("thumbnail_url")]
    public string? ThumbnailUrl { get; set; }
}
