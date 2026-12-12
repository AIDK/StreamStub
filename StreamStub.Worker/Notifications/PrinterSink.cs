using StreamStub.Worker.Printing;
using StreamStub.Worker.TwitchApi;

namespace StreamStub.Worker.Notifications;

public sealed class PrinterSink(
    SlipRenderer renderer,
    EscPosEncoder encoder,
    IPrinterTransport transport,
    ILogger<PrinterSink> logger,
    string? previewDirectory = null) : INotificationSink
{
    public async Task NotifyAsync(LiveStream stream, CancellationToken ct)
    {
        using var bitmap = renderer.Render(Slip.From(stream));
        var bytes = encoder.Encode(bitmap);

        await transport.WriteAsync(bytes, ct);

        logger.LogInformation("Printed slip for {Streamer}", stream.UserName);

        SavePreview(bitmap);
    }

    // A PNG of exactly what was sent, so a slip can be checked without a printer. Never blocks printing.
    private void SavePreview(SkiaSharp.SKBitmap bitmap)
    {
        if (string.IsNullOrWhiteSpace(previewDirectory))
            return;

        try
        {
            Directory.CreateDirectory(previewDirectory);

            var unique = Guid.NewGuid().ToString("N")[..6];
            var path = Path.Combine(previewDirectory, $"slip-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{unique}.png");
            SlipRenderer.SavePng(bitmap, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not save the slip preview");
        }
    }
}
