using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Tracking;

public sealed class LiveStateTracker(TimeSpan coolDown)
{
    private bool _initiated;
    private HashSet<string> _liveStreamIds = [];
    private Dictionary<string, DateTimeOffset> _lastSeen = [];

    public IReadOnlyList<LiveStream> Update(IReadOnlyList<LiveStream> live, DateTimeOffset now)
    {
        //STEP: first poll
        if (!_initiated)
        {
            //NOTE: when tracker runs for the first time we remember who's live and announce nobody
            // (everybody is seen as-if they went live now)
            foreach (var liveStream in live)
            {
                _liveStreamIds.Add(liveStream.Id);
                _lastSeen[liveStream.UserId] = now;
            }

            _initiated = true;
            return [];
        }

        //STEP: decide whether stream is new or not (second poll)
        var announced = new List<LiveStream>();
        foreach (var stream in live)
        {
            var isNew = !_liveStreamIds.Contains(stream.Id);

            //NOTE: we determine a stream's last seen activity (go live) and only if stream was last seen more
            // than the cooldown (x number of minutes) ago does it get flagged as 'NEW' again and gets added to the "announced" list.
            var seenRecently = _lastSeen.TryGetValue(stream.UserId, out var lastSeen)
                && now - lastSeen < coolDown;

            if (isNew && !seenRecently)
                announced.Add(stream);
        }

        //STEP: update the state for the next poll
        _liveStreamIds = live.Select(s => s.Id).ToHashSet();
        foreach (var stream in live)
            _lastSeen[stream.UserId] = now;

        return announced;
    }
}
