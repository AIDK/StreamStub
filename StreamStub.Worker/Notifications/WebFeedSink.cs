using StreamStub.Worker.TwitchApi;
using StreamStub.Worker.Web;

namespace StreamStub.Worker.Notifications;

// Puts each announcement in the feed the web page shows.
public sealed class WebFeedSink(StatusStore store) : INotificationSink
{
    public Task NotifyAsync(LiveStream stream, CancellationToken ct)
    {
        store.RecordAnnouncement(stream, DateTimeOffset.UtcNow);
        return Task.CompletedTask;
    }
}
