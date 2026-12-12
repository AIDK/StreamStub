using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Notifications;

// Fans one announcement out to several sinks; a failing sink never blocks the others.
public sealed class CompositeSink(IReadOnlyList<INotificationSink> sinks, ILogger<CompositeSink> logger) : INotificationSink
{
    public async Task NotifyAsync(LiveStream stream, CancellationToken ct)
    {
        foreach (var sink in sinks)
        {
            try
            {
                await sink.NotifyAsync(stream, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogError(ex, "{Sink} failed for {Streamer}", sink.GetType().Name, stream.UserLogin);
            }
        }
    }
}
