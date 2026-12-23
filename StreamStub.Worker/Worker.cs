using StreamStub.Worker.Notifications;
using StreamStub.Worker.Tracking;
using StreamStub.Worker.TwitchApi;
using StreamStub.Worker.Web;

namespace StreamStub.Worker;

public class Worker(
    ILogger<Worker> logger,
    INotificationSink sink,
    TwitchApiClient client,
    LiveStateTracker tracker,
    StatusStore status) : BackgroundService
{
    private string? _userId;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(status.PollInterval);

        do
        {
            await PollOnceAsync(stoppingToken);

        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    // HttpClient timeouts surface as TaskCanceledException, so check the token, not the exception type.
    internal async Task PollOnceAsync(CancellationToken ct)
    {
        IReadOnlyList<LiveStream> streams;

        try
        {
            _userId ??= (await client.GetCurrentUserAsync(ct)).Id;
            streams = await client.GetFollowedStreamsAsync(_userId, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Poll failed, will retry next tick");
            status.RecordPollFailure(DateTimeOffset.UtcNow, ex.Message);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        status.RecordPollSuccess(now, streams);

        var announced = tracker.Update(streams, now);
        foreach (var stream in announced)
        {
            try
            {
                await sink.NotifyAsync(stream, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogError(ex, "Failed to notify for {Streamer}", stream.UserLogin);
            }
        }
    }
}
