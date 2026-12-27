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
    private const int EscalateAfter = 5;

    private string? _userId;
    private int _failures;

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
            LogPollFailure(ex);
            status.RecordPollFailure(DateTimeOffset.UtcNow, ex.Message);
            return;
        }

        if (_failures > 0)
        {
            logger.LogInformation("Poll recovered after {Count} failures", _failures);
            _failures = 0;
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

    // The stack trace once per outage, then one line per poll, at error level once it has clearly not blown over.
    private void LogPollFailure(Exception ex)
    {
        _failures++;

        if (_failures == 1)
            logger.LogWarning(ex, "Poll failed, will retry next tick");
        else
            logger.Log(_failures < EscalateAfter ? LogLevel.Warning : LogLevel.Error,
                "Poll still failing ({Count} in a row): {Message}", _failures, ex.Message);
    }
}
