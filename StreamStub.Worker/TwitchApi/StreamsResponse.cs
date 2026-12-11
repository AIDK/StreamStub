using System.Text.Json.Serialization;

namespace StreamStub.Worker.TwitchApi;

public sealed class StreamsResponse
{
    [JsonPropertyName("data")]
    public required LiveStream[] Data { get; set; }

    [JsonPropertyName("pagination")]
    public Pagination? Pagination { get; set; }
}
