using Microsoft.Extensions.Logging.Abstractions;
using StreamStub.Worker.Notifications;
using StreamStub.Worker.Printing;
using StreamStub.Worker.TwitchApi;

namespace StreamStub.Tests;

public class PrinterSinkTests
{
    private static readonly DateTimeOffset Started = new(2026, 3, 14, 18, 30, 0, TimeSpan.Zero);

    private static LiveStream Stream(string login = "some_streamer", string name = "Some Streamer") => new()
    {
        Id = "1",
        UserId = "42",
        UserLogin = login,
        UserName = name,
        GameName = "Elden Ring",
        Title = "Title",
        StartedAt = Started
    };

    private sealed class RecordingTransport : IPrinterTransport
    {
        public List<byte[]> Written { get; } = [];

        public Task WriteAsync(byte[] data, CancellationToken ct)
        {
            Written.Add(data);
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingSink(bool fails = false) : INotificationSink
    {
        public List<string> Announced { get; } = [];

        public Task NotifyAsync(LiveStream stream, CancellationToken ct)
        {
            if (fails)
                throw new InvalidOperationException("boom");

            Announced.Add(stream.UserLogin);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task The_printer_sink_sends_the_encoded_slip_to_the_transport()
    {
        var renderer = new SlipRenderer(TimeZoneInfo.Utc);
        var encoder = new EscPosEncoder();
        var transport = new RecordingTransport();
        var sink = new PrinterSink(renderer, encoder, transport, NullLogger<PrinterSink>.Instance);

        await sink.NotifyAsync(Stream(), CancellationToken.None);

        using var bitmap = renderer.Render(Slip.From(Stream()));
        var written = Assert.Single(transport.Written);
        Assert.Equal(encoder.Encode(bitmap), written);
    }

    [Fact]
    public async Task Each_announcement_prints_its_own_slip()
    {
        var transport = new RecordingTransport();
        var sink = new PrinterSink(new SlipRenderer(TimeZoneInfo.Utc), new EscPosEncoder(), transport, NullLogger<PrinterSink>.Instance);

        await sink.NotifyAsync(Stream("alice", "Alice"), CancellationToken.None);
        await sink.NotifyAsync(Stream("bob", "Bob"), CancellationToken.None);

        Assert.Equal(2, transport.Written.Count);
        Assert.NotEqual(transport.Written[0], transport.Written[1]);
    }

    [Fact]
    public async Task The_composite_sink_notifies_every_sink()
    {
        var first = new RecordingSink();
        var second = new RecordingSink();
        var composite = new CompositeSink([first, second], NullLogger<CompositeSink>.Instance);

        await composite.NotifyAsync(Stream(), CancellationToken.None);

        Assert.Equal(["some_streamer"], first.Announced);
        Assert.Equal(["some_streamer"], second.Announced);
    }

    [Fact]
    public async Task A_failing_sink_does_not_stop_the_next_one()
    {
        var healthy = new RecordingSink();
        var composite = new CompositeSink([new RecordingSink(fails: true), healthy], NullLogger<CompositeSink>.Instance);

        await composite.NotifyAsync(Stream(), CancellationToken.None);

        Assert.Equal(["some_streamer"], healthy.Announced);
    }

    [Fact]
    public async Task A_real_shutdown_still_propagates_through_the_composite()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var composite = new CompositeSink([new CancellingSink()], NullLogger<CompositeSink>.Instance);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => composite.NotifyAsync(Stream(), cts.Token));
    }

    private sealed class CancellingSink : INotificationSink
    {
        public Task NotifyAsync(LiveStream stream, CancellationToken ct) => throw new OperationCanceledException(ct);
    }
}
