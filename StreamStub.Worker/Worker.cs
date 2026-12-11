using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker;

public class Worker(ILogger<Worker> logger, TwitchApiClient client) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var user = await client.GetCurrentUserAsync(stoppingToken);
        var channels = await client.GetFollowedChannelsAsync(user.Id, stoppingToken);

        logger.LogInformation("Following {Count} channels, e.g {Sample}", 
            channels.Count,
            string.Join(",", channels.Take(5).Select(z => z.BroadcasterLogin)));
    }
}
