using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Notifications;

public sealed class ConsoleSink(ILogger<ConsoleSink> logger) : INotificationSink
{
    public Task NotifyAsync(LiveStream stream, CancellationToken ct)
    {
        var streamerDisplayName = stream.UserName;
        var startedAt = stream.StartedAt.ToLocalTime();
        var streamUrl = $"https://twitch.tv/{stream.UserLogin}";

        logger.LogInformation("{Streamer} just went live at {StartedAt:HH:mm}: {Url}", streamerDisplayName, startedAt, streamUrl);

        return Task.CompletedTask;
    }
}
