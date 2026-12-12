using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Notifications;

public interface INotificationSink
{
    Task NotifyAsync(LiveStream stream, CancellationToken ct);
}
