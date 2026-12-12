using StreamStub.Worker.Printing;
using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Notifications;

public sealed class PrinterSink(
    SlipRenderer renderer,
    EscPosEncoder encoder,
    IPrinterTransport transport,
    ILogger<PrinterSink> logger) : INotificationSink
{
    public async Task NotifyAsync(LiveStream stream, CancellationToken ct)
    {
        using var bitmap = renderer.Render(Slip.From(stream));
        var bytes = encoder.Encode(bitmap);

        await transport.WriteAsync(bytes, ct);

        logger.LogInformation("Printed slip for {Streamer}", stream.UserName);
    }
}
