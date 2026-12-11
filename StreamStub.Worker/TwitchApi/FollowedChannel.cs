using System.Text.Json.Serialization;

namespace StreamStub.Worker.TwitchApi;

public sealed class FollowedChannel
{
    [JsonPropertyName("broadcaster_id")]
    public required string BroadcasterId { get; set; }

    [JsonPropertyName("broadcaster_login")]
    public required string BroadcasterLogin { get; set; }

    [JsonPropertyName("broadcaster_name")]
    public required string BroadcasterName { get; set; }

    [JsonPropertyName("followed_at")]
    public DateTimeOffset FollowedAt { get; set; }

}
