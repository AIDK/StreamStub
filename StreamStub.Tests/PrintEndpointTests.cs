using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;
using StreamStub.Worker.Notifications;
using StreamStub.Worker.TwitchApi;
using StreamStub.Worker.Web;

namespace StreamStub.Tests;

public class PrintEndpointTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static StatusStore NewStore() => new(TimeSpan.FromSeconds(60), true, "Printer", T0);

    private static LiveStream Stream() => new()
    {
        Id = "1", UserId = "u1", UserLogin = "one", UserName = "ONE", GameName = "Game", Title = "Title", ViewerCount = 5, StartedAt = T0,
    };

    private sealed class FakeSink(Exception? fail = null) : INotificationSink
    {
        public List<LiveStream> Printed { get; } = [];

        public Task NotifyAsync(LiveStream stream, CancellationToken ct)
        {
            if (fail is not null)
                throw fail;

            Printed.Add(stream);
            return Task.CompletedTask;
        }
    }

    private static int? Code(IResult result) => (result as IStatusCodeHttpResult)?.StatusCode;

    [Fact]
    public void GetLive_returns_the_live_stream_or_null()
    {
        var store = NewStore();
        store.RecordPollSuccess(T0, [Stream()]);

        Assert.Equal("one", store.GetLive("u1")?.UserLogin);
        Assert.Null(store.GetLive("nobody"));

        store.RecordPollSuccess(T0.AddMinutes(1), []);
        Assert.Null(store.GetLive("u1"));
    }

    [Fact]
    public async Task Without_a_printer_it_returns_409()
    {
        var store = NewStore();
        store.RecordPollSuccess(T0, [Stream()]);

        var result = await StatusEndpoints.PrintSlipAsync("u1", store, null, NullLogger.Instance, CancellationToken.None);

        Assert.Equal(StatusCodes.Status409Conflict, Code(result));
    }

    [Fact]
    public async Task A_channel_that_is_not_live_returns_404_and_prints_nothing()
    {
        var sink = new FakeSink();

        var result = await StatusEndpoints.PrintSlipAsync("u1", NewStore(), sink, NullLogger.Instance, CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, Code(result));
        Assert.Empty(sink.Printed);
    }

    [Fact]
    public async Task A_live_channel_is_printed_and_shows_a_last_slip_but_is_not_announced()
    {
        var store = NewStore();
        store.SetFollowed([new FollowedChannel { BroadcasterId = "u1", BroadcasterLogin = "one", BroadcasterName = "ONE" }], null);
        store.RecordPollSuccess(T0, [Stream()]);
        var sink = new FakeSink();

        var result = await StatusEndpoints.PrintSlipAsync("u1", store, sink, NullLogger.Instance, CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, Code(result));
        Assert.Single(sink.Printed);

        var snapshot = store.Snapshot();
        Assert.NotNull(snapshot.Channels.Single().LastSlipAt);
        Assert.Equal(0, snapshot.SlipsAnnounced);
        Assert.Empty(snapshot.Events);
    }

    [Fact]
    public async Task A_printer_failure_returns_500_and_records_no_slip()
    {
        var store = NewStore();
        store.SetFollowed([new FollowedChannel { BroadcasterId = "u1", BroadcasterLogin = "one", BroadcasterName = "ONE" }], null);
        store.RecordPollSuccess(T0, [Stream()]);

        var result = await StatusEndpoints.PrintSlipAsync("u1", store, new FakeSink(new IOException("offline")), NullLogger.Instance, CancellationToken.None);

        Assert.Equal(StatusCodes.Status500InternalServerError, Code(result));
        Assert.Null(store.Snapshot().Channels.Single().LastSlipAt);
    }
}
