using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Web;

// Keeps the page's list of followed channels (and their avatars) fresh. Runs apart from the poller,
// so the poll loop's request sequence stays exactly as it was.
public sealed class ChannelsRefresher(ILogger<ChannelsRefresher> logger, TwitchApiClient client, StatusStore store) : BackgroundService
{
    internal static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(10);
    internal static readonly TimeSpan RetryInterval = TimeSpan.FromMinutes(1);

    private string? _userId;
    private bool _failing;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var ok = await RefreshOnceAsync(stoppingToken);
            await Task.Delay(ok ? RefreshInterval : RetryInterval, stoppingToken);
        }
    }

    internal async Task<bool> RefreshOnceAsync(CancellationToken ct)
    {
        IReadOnlyList<FollowedChannel> channels;

        try
        {
            _userId ??= (await client.GetCurrentUserAsync(ct)).Id;
            channels = await client.GetFollowedChannelsAsync(_userId, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // The stack trace once per outage; this retries every minute.
            if (_failing)
                logger.LogWarning("Still could not load the followed channels: {Message}", ex.Message);
            else
                logger.LogWarning(ex, "Could not load the followed channels for the web page, will retry");

            _failing = true;
            return false;
        }

        _failing = false;

        // Avatars are decoration: without them the page falls back to initials.
        Dictionary<string, string>? avatars = null;
        try
        {
            var users = await client.GetUsersAsync(channels.Select(c => c.BroadcasterId), ct);
            avatars = [];
            foreach (var user in users)
                avatars[user.Id] = user.ProfileImageUrl;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Could not load channel avatars for the web page");
        }

        store.SetFollowed(channels, avatars);
        return true;
    }
}
