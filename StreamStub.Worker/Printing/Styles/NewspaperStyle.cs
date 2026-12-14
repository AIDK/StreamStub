using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Newspaper front page: dated header, masthead, a headline that shrinks to fit, a short "article" and a QR code.
public sealed class NewspaperStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const int ColumnWidth = 290;
    private const int DividerX = 325;
    private const int QrSize = 200;
    private const int BodyMaxLines = 9;

    public override string Name => "newspaper";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var masthead = fonts.Get("Times New Roman", SKFontStyle.Bold);
        var headlineFace = fonts.Get("Georgia", SKFontStyle.Bold);
        var bodyFace = fonts.Get("Georgia");
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var y = 18f;
        Text(canvas, slip.LongDate, italic, 22, Margin, y, SKTextAlign.Left);
        Text(canvas, $"{slip.Time} EDITION", italic, 22, Width - Margin, y, SKTextAlign.Right);
        y = DoubleRule(canvas, y + 34) + 10;
        y = Text(canvas, "THE STREAM TIMES", masthead, 56, Width / 2f, y, SKTextAlign.Center, Width - 30) + 6;
        y = DoubleRule(canvas, y) + 16;

        var headline = $"{slip.Name.ToUpperInvariant()} GOES LIVE";
        y = Fitted(canvas, fonts.For(headlineFace, headline), headline, y, Width / 2f, SKTextAlign.Center, Width - 2 * Margin, 58, 20, 3) + 8;

        var subhead = slip.HasGame ? $"Fans rush to follow {slip.Game} broadcast" : "Fans rush to follow the broadcast";
        y = Text(canvas, subhead, fonts.For(italic, subhead), 28, Width / 2f, y, SKTextAlign.Center, Width - 2 * Margin) + 14;
        Fill(canvas, Margin, y, Width - 2 * Margin, 2);
        y += 18;

        var columnTop = y;
        var body = BuildBody(slip);
        var bodyBottom = Paragraph(canvas, body, fonts.For(bodyFace, body), 24, Margin, columnTop, ColumnWidth, BodyMaxLines);

        var qrBottom = Qr(canvas, slip.Url, 445, columnTop, QrSize);
        var labelBottom = Text(canvas, "SCAN TO READ MORE", label, 22, 445, qrBottom + 8, SKTextAlign.Center, Width - Margin - 336);

        var bottom = Math.Max(bodyBottom, labelBottom) + 14;
        Fill(canvas, DividerX, columnTop, 2, bottom - columnTop - 6);
        return DoubleRule(canvas, bottom) + BottomPadding;
    }

    private static string BuildBody(SlipDetails slip)
    {
        var playing = slip.HasGame ? $" Playing {slip.Game}." : "";
        return $"TWITCH — {slip.Name} began broadcasting at {slip.Time} on {slip.Weekday}.{playing} Readers may follow the story live by scanning the code.";
    }

    private static float DoubleRule(SKCanvas canvas, float y)
    {
        Fill(canvas, Margin, y, Width - 2 * Margin, 6);
        Fill(canvas, Margin, y + 11, Width - 2 * Margin, 2);
        return y + 13;
    }
}
