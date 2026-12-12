using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Printing;

public sealed record Slip(string StreamerName, DateTimeOffset StartedAt, string Url, string GameName)
{
    // Twitch logins are plain ASCII, so this is always drawable even when the display name is not.
    public string Login => Url[(Url.LastIndexOf('/') + 1)..];

    public static Slip From(LiveStream stream) =>
        new(stream.UserName, stream.StartedAt, $"https://twitch.tv/{stream.UserLogin}", stream.GameName);
}
