using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Printing;

public sealed record Slip(string StreamerName, DateTimeOffset StartedAt, string Url, string GameName)
{
    public static Slip From(LiveStream stream) =>
        new(stream.UserName, stream.StartedAt, $"https://twitch.tv/{stream.UserLogin}", stream.GameName);
}
