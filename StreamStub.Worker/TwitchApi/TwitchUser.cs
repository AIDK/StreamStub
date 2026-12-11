using System.Text.Json.Serialization;

namespace StreamStub.Worker.TwitchApi;

public sealed class TwitchUser
{
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    [JsonPropertyName("login")]
    public required string Login { get; set; }

    [JsonPropertyName("display_name")]
    public required string DisplayName { get; set; }

    [JsonPropertyName("profile_image_url")]
    public required string ProfileImageUrl { get; set; }
}
