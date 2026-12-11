using System.Text.Json.Serialization;

namespace StreamStub.Worker.TwitchApi;

public sealed class FollowedChannelsResponse
{
    [JsonPropertyName("data")]
    public required FollowedChannel[] Data { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("pagination")]
    public Pagination? Pagination { get; set; }
}
