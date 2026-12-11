using System.Text.Json.Serialization;

namespace StreamStub.Worker.TwitchApi;

public sealed class UsersResponse
{
    [JsonPropertyName("data")]
    public required TwitchUser[] Data { get; set; }
}

