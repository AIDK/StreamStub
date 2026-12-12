using StreamStub.Worker.Notifications;
using StreamStub.Worker.Tracking;
using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker;

public class Worker(ILogger<Worker> logger, INotificationSink sink, TwitchApiClient client, LiveStateTracker tracker) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        //STEP: get current user id once, before the loop
        var user = await client.GetCurrentUserAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));

        do
        {
            //STEP: loop: poll now, then wait timer.WaitForNextTickAsync(stoppingToken)
            await PollOnceAsync(user.Id, stoppingToken);

        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task PollOnceAsync(string userId, CancellationToken ct)
    {
        IReadOnlyList<LiveStream> streams;

        try
        {
            //STEP: fetch followed streams
            streams = await client.GetFollowedStreamsAsync(userId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Poll failed, will retry next tick");
            return;
        }

        //STEP: update our tracker
        var announced = tracker.Update(streams, DateTimeOffset.UtcNow);

        //STEP: generate slip for every "new" go live
        foreach (var stream in announced)
        {
            try
            {
                await sink.NotifyAsync(stream, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Failed to notify for {Streamer}", stream.UserLogin);
            }
        }
    }
}
