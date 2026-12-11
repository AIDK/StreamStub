using System.Text.Json.Serialization;

namespace StreamStub.Worker.TwitchApi;

public sealed class Pagination
{
    [JsonPropertyName("cursor")]
    public string? Cursor { get; set; }
}
