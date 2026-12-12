using StreamStub.Worker.Printing;
using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Notifications;

public sealed class ConsoleSink(ILogger<ConsoleSink> logger) : INotificationSink
{
    public Task NotifyAsync(LiveStream stream, CancellationToken ct)
    {
        var slip = Slip.From(stream);
        logger.LogInformation("{Streamer} just went live at {StartedAt:HH:mm}: {Url}", slip.StreamerName, slip.StartedAt.ToLocalTime(), slip.Url);

        return Task.CompletedTask;
    }
}
