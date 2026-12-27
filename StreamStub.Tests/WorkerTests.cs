using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StreamStub.Worker.Notifications;
using StreamStub.Worker.Tracking;
using StreamStub.Worker.TwitchApi;
using StreamStub.Worker.TwitchAuth;
using StreamStub.Worker.Web;

namespace StreamStub.Tests;

public class WorkerTests
{
    private const string UserJson = """{ "data": [ { "id": "1", "login": "me", "display_name": "Me", "profile_image_url": "https://example.com/p.png" } ] }""";

    private static string StreamJson(string id, string login) =>
        $$"""{ "id": "{{id}}", "user_id": "u{{id}}", "user_login": "{{login}}", "user_name": "{{login}}", "game_name": "g", "title": "t", "viewer_count": 1, "started_at": "2026-01-01T10:00:00Z", "thumbnail_url": "x" }""";

    private static string StreamsJson(params string[] streams) =>
        $$"""{ "data": [ {{string.Join(",", streams)}} ], "pagination": {} }""";

    private sealed class FakeTokens : IAccessTokenProvider
    {
        public Task<string> GetAccessTokenAsync(CancellationToken ct) => Task.FromResult("test-token");
        public Task<string> RefreshAccessTokenAsync(string rejectedToken, CancellationToken ct) => Task.FromResult("fresh-token");
    }

    // Each step answers one request; a step may throw to simulate a network failure.
    private sealed class ScriptedHandler(params Func<HttpResponseMessage>[] steps) : HttpMessageHandler
    {
        private readonly Queue<Func<HttpResponseMessage>> _steps = new(steps);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(_steps.Dequeue()());
    }

    private sealed class RecordingSink(string? failFor = null) : INotificationSink
    {
        public List<string> Announced { get; } = [];

        public Task NotifyAsync(LiveStream stream, CancellationToken ct)
        {
            if (stream.UserLogin == failFor)
                throw new InvalidOperationException("printer on fire");

            Announced.Add(stream.UserLogin);
            return Task.CompletedTask;
        }
    }

    private static Func<HttpResponseMessage> Ok(string body) =>
        () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static Func<HttpResponseMessage> Throws(Exception ex) => () => throw ex;

    private static StreamStub.Worker.Worker CreateWorker(RecordingSink sink, params Func<HttpResponseMessage>[] steps) =>
        CreateWorker(sink, NewStatus(), steps);

    private static StatusStore NewStatus() => new(TimeSpan.FromSeconds(60), true, "P");

    private sealed class RecordingLogger : ILogger<StreamStub.Worker.Worker>
    {
        public List<(LogLevel Level, Exception? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, exception));
    }

    private static StreamStub.Worker.Worker CreateWorker(RecordingSink sink, StatusStore status, params Func<HttpResponseMessage>[] steps) =>
        CreateWorker(sink, status, NullLogger<StreamStub.Worker.Worker>.Instance, steps);

    private static StreamStub.Worker.Worker CreateWorker(RecordingSink sink, StatusStore status, ILogger<StreamStub.Worker.Worker> logger, params Func<HttpResponseMessage>[] steps)
    {
        var client = new TwitchApiClient(
            new HttpClient(new ScriptedHandler(steps)) { BaseAddress = new Uri("https://api.twitch.tv/helix/") },
            new FakeTokens(),
            Options.Create(new TwitchOptions { ClientId = "client" }));

        return new StreamStub.Worker.Worker(
            logger,
            sink,
            client,
            new LiveStateTracker(TimeSpan.FromMinutes(30)),
            status);
    }

    [Fact]
    public async Task A_http_timeout_is_logged_and_skipped_not_thrown()
    {
        var sink = new RecordingSink();
        var worker = CreateWorker(sink,
            Ok(UserJson),
            Throws(new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout")));

        await worker.PollOnceAsync(CancellationToken.None);

        Assert.Empty(sink.Announced);
    }

    [Fact]
    public async Task A_real_shutdown_still_propagates()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var worker = CreateWorker(new RecordingSink(), Throws(new OperationCanceledException(cts.Token)));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => worker.PollOnceAsync(cts.Token));
    }

    [Fact]
    public async Task A_failed_poll_does_not_touch_the_tracker()
    {
        var sink = new RecordingSink();
        var worker = CreateWorker(sink,
            Ok(UserJson), Ok(StreamsJson(StreamJson("10", "alice"))),
            Throws(new HttpRequestException("network down")),
            Ok(StreamsJson(StreamJson("10", "alice"))));

        await worker.PollOnceAsync(CancellationToken.None); // baseline
        await worker.PollOnceAsync(CancellationToken.None); // fails
        await worker.PollOnceAsync(CancellationToken.None); // alice is still live, not new

        Assert.Empty(sink.Announced);
    }

    [Fact]
    public async Task A_new_stream_after_the_baseline_is_announced()
    {
        var sink = new RecordingSink();
        var worker = CreateWorker(sink,
            Ok(UserJson), Ok(StreamsJson()),
            Ok(StreamsJson(StreamJson("10", "alice"))));

        await worker.PollOnceAsync(CancellationToken.None);
        await worker.PollOnceAsync(CancellationToken.None);

        Assert.Equal(["alice"], sink.Announced);
    }

    [Fact]
    public async Task A_failing_sink_does_not_stop_the_other_announcements()
    {
        var sink = new RecordingSink(failFor: "alice");
        var worker = CreateWorker(sink,
            Ok(UserJson), Ok(StreamsJson()),
            Ok(StreamsJson(StreamJson("10", "alice"), StreamJson("11", "bob"))));

        await worker.PollOnceAsync(CancellationToken.None);
        await worker.PollOnceAsync(CancellationToken.None);

        Assert.Equal(["bob"], sink.Announced);
    }

    [Fact]
    public async Task A_successful_poll_updates_the_status_with_who_is_live()
    {
        var status = NewStatus();
        var worker = CreateWorker(new RecordingSink(), status, Ok(UserJson), Ok(StreamsJson(StreamJson("10", "alice"))));

        await worker.PollOnceAsync(CancellationToken.None);

        var snapshot = status.Snapshot();
        Assert.Equal("online", snapshot.State);
        Assert.Equal(1, snapshot.LiveCount);
        Assert.Equal("alice", snapshot.Channels.Single().Login);
    }

    [Fact]
    public async Task A_failed_poll_puts_the_status_in_error_and_the_next_success_clears_it()
    {
        var status = NewStatus();
        var worker = CreateWorker(new RecordingSink(), status,
            Ok(UserJson), Throws(new HttpRequestException("network down")),
            Ok(StreamsJson()));

        await worker.PollOnceAsync(CancellationToken.None);
        Assert.Equal("error", status.Snapshot().State);
        Assert.Equal("network down", status.Snapshot().LastError);

        await worker.PollOnceAsync(CancellationToken.None);
        Assert.Equal("online", status.Snapshot().State);
        Assert.Null(status.Snapshot().LastError);
    }

    [Fact]
    public async Task Repeat_failures_log_one_line_then_escalate_and_report_recovery()
    {
        var logger = new RecordingLogger();
        var down = Throws(new HttpRequestException("network down"));
        var worker = CreateWorker(new RecordingSink(), NewStatus(), logger,
            Ok(UserJson), down, down, down, down, down, Ok(StreamsJson()), down);

        for (var i = 0; i < 7; i++)
            await worker.PollOnceAsync(CancellationToken.None);

        Assert.Equal(
            [LogLevel.Warning, LogLevel.Warning, LogLevel.Warning, LogLevel.Warning, LogLevel.Error, LogLevel.Information, LogLevel.Warning],
            logger.Entries.Select(e => e.Level));
        Assert.Equal([true, false, false, false, false, false, true], logger.Entries.Select(e => e.Exception is not null));
    }
}
