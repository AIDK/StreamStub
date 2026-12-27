using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Web;

public sealed record ChannelStatus(
    string UserId,
    string Login,
    string Name,
    string? AvatarUrl,
    bool Live,
    string? Game,
    string? Title,
    int Viewers,
    DateTimeOffset? StartedAt,
    DateTimeOffset? LastSlipAt);

public sealed record FeedEvent(
    DateTimeOffset At,
    string Login,
    string Name,
    string Game,
    string Title,
    int Viewers,
    string Url);

public sealed record StatusSnapshot(
    string State, // "starting" until the first poll finishes, then "online", "error" while polls are failing, or "setup"
    DateTimeOffset StartedAt,
    DateTimeOffset? LastPollAt,
    DateTimeOffset? LastSuccessAt,
    string? LastError,
    int ConsecutiveFailures,
    int PollIntervalSeconds,
    bool FollowedLoaded,
    int FollowedCount,
    int LiveCount,
    int SlipsAnnounced,
    bool PrinterEnabled,
    string? PrinterName,
    IReadOnlyList<ChannelStatus> Channels,
    IReadOnlyList<FeedEvent> Events);

// What the web page shows. Written by the poller, the channel refresher and the web sink; read by the endpoints.
public sealed class StatusStore(TimeSpan pollInterval, bool printerEnabled, string? printerName, DateTimeOffset? startedAt = null)
{
    public const int MaxEvents = 50;

    private readonly object _gate = new();
    private readonly DateTimeOffset _startedAt = startedAt ?? DateTimeOffset.UtcNow;
    private readonly LinkedList<FeedEvent> _events = [];
    private readonly Dictionary<string, DateTimeOffset> _lastSlip = [];

    private Dictionary<string, LiveStream> _live = [];
    private List<FollowedChannel> _followed = [];
    private Dictionary<string, string> _avatars = [];
    private bool _followedLoaded;
    private bool _setupNeeded;
    private DateTimeOffset? _lastPollAt;
    private DateTimeOffset? _lastSuccessAt;
    private string? _lastError;
    private int _failures;
    private int _slips;

    private long _version;
    private TaskCompletionSource _changed = NewSignal();

    public TimeSpan PollInterval => pollInterval;

    public long Version
    {
        get { lock (_gate) return _version; }
    }

    public void RecordPollSuccess(DateTimeOffset now, IReadOnlyList<LiveStream> live)
    {
        lock (_gate)
        {
            _lastPollAt = now;
            _lastSuccessAt = now;
            _lastError = null;
            _failures = 0;

            _live = [];
            foreach (var stream in live)
                _live[stream.UserId] = stream;

            Bump();
        }
    }

    // The last known live set is kept: a failed poll says nothing about who is live.
    public void RecordPollFailure(DateTimeOffset now, string error)
    {
        lock (_gate)
        {
            _lastPollAt = now;
            _lastError = error;
            _failures++;
            Bump();
        }
    }

    // A missing setting: nothing is polled until it is fixed and StreamStub is restarted.
    public void RecordSetupError(string error)
    {
        lock (_gate)
        {
            _setupNeeded = true;
            _lastError = error;
            Bump();
        }
    }

    public LiveStream? GetLive(string userId)
    {
        lock (_gate)
        {
            return _live.GetValueOrDefault(userId);
        }
    }

    // A slip printed by hand from the page: shows as the channel's last slip, but is not an announcement.
    public void RecordManualSlip(string userId, DateTimeOffset now)
    {
        lock (_gate)
        {
            _lastSlip[userId] = now;
            Bump();
        }
    }

    public void RecordAnnouncement(LiveStream stream, DateTimeOffset now)
    {
        lock (_gate)
        {
            _events.AddFirst(new FeedEvent(now, stream.UserLogin, stream.UserName, stream.GameName, stream.Title, stream.ViewerCount,
                $"https://twitch.tv/{stream.UserLogin}"));

            while (_events.Count > MaxEvents)
                _events.RemoveLast();

            _lastSlip[stream.UserId] = now;
            _slips++;
            Bump();
        }
    }

    // A null avatar map keeps the avatars we already have, so a failed avatar lookup does not blank the page.
    public void SetFollowed(IReadOnlyList<FollowedChannel> channels, IReadOnlyDictionary<string, string>? avatars)
    {
        lock (_gate)
        {
            _followed = [.. channels];
            _followedLoaded = true;

            if (avatars is not null)
                _avatars = new Dictionary<string, string>(avatars);

            Bump();
        }
    }

    public StatusSnapshot Snapshot()
    {
        lock (_gate)
        {
            var channels = new List<ChannelStatus>();
            var seen = new HashSet<string>();

            foreach (var followed in _followed)
            {
                if (!seen.Add(followed.BroadcasterId))
                    continue;

                _live.TryGetValue(followed.BroadcasterId, out var stream);
                channels.Add(ToStatus(followed.BroadcasterId, followed.BroadcasterLogin, followed.BroadcasterName, stream));
            }

            // Live channels the follow list has not caught up with yet (it refreshes every few minutes).
            foreach (var stream in _live.Values)
            {
                if (seen.Add(stream.UserId))
                    channels.Add(ToStatus(stream.UserId, stream.UserLogin, stream.UserName, stream));
            }

            channels.Sort((a, b) =>
            {
                if (a.Live != b.Live)
                    return a.Live ? -1 : 1;

                return a.Live
                    ? b.Viewers.CompareTo(a.Viewers)
                    : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            var state = _setupNeeded ? "setup" : _lastPollAt is null ? "starting" : _failures > 0 ? "error" : "online";

            return new StatusSnapshot(
                state, _startedAt, _lastPollAt, _lastSuccessAt, _lastError, _failures,
                (int)pollInterval.TotalSeconds, _followedLoaded, _followed.Count, _live.Count, _slips,
                printerEnabled, printerName, channels, [.. _events]);
        }
    }

    // Completes when the version moves past the one the caller last saw.
    public Task WaitForChangeAsync(long seenVersion, CancellationToken ct)
    {
        lock (_gate)
        {
            return _version != seenVersion ? Task.CompletedTask : _changed.Task.WaitAsync(ct);
        }
    }

    private ChannelStatus ToStatus(string userId, string login, string name, LiveStream? stream) => new(
        userId, login, name,
        _avatars.GetValueOrDefault(userId),
        stream is not null,
        stream?.GameName,
        stream?.Title,
        stream?.ViewerCount ?? 0,
        stream?.StartedAt,
        _lastSlip.TryGetValue(userId, out var slip) ? slip : null);

    // Callers hold _gate.
    private void Bump()
    {
        _version++;
        var old = _changed;
        _changed = NewSignal();
        old.TrySetResult();
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
