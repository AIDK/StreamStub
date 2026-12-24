using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Greeting-card slip: a double frame with snowflake corners, holly on top and a short Christmas message.
public sealed class ChristmasCardStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Frame = Margin;
    private const float Pad = 40;
    private const int QrSize = 190;

    public override string Name => "xmas-card";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var cl = Frame + Pad;
        var cr = Width - Frame - Pad;
        var cw = cr - cl;
        var centre = Width / 2f;

        var y = Frame + 30;
        ChristmasDraw.Holly(canvas, centre, y + 28, 70);
        y += 72;
        y = Text(canvas, "Season's", italic, 34, centre, y, SKTextAlign.Center, cw) + 0;
        y = Text(canvas, "Greetings", heading, 56, centre, y, SKTextAlign.Center, cw) + 10;
        Fill(canvas, centre - 90, y, 180, 3);
        y += 18;

        var name = slip.Name;
        y = Text(canvas, "Warm wishes from", italic, 22, centre, y, SKTextAlign.Center, cw) + 2;
        y = Fitted(canvas, fonts.For(heading, name), name, y, centre, SKTextAlign.Center, cw, 46, 22, 2) + 6;

        var message = slip.HasGame
            ? $"is live on Twitch, playing {slip.Game}. Come and spend Christmas with the stream."
            : "is live on Twitch. Come and spend Christmas with the stream.";
        y = Paragraph(canvas, message, fonts.For(italic, message), 26, centre, y, cw, 4, SKTextAlign.Center, 4) + 12;

        y = Qr(canvas, slip.Url, centre, y, QrSize) + 10;
        y = Text(canvas, "SCAN TO JOIN IN", label, 20, centre, y, SKTextAlign.Center, cw) + 6;
        y = Text(canvas, $"{slip.LongDate}  ·  {slip.Time}", italic, 18, centre, y, SKTextAlign.Center, cw) + 26;

        var bottom = y;
        StrokeRect(canvas, new SKRect(Frame, Frame, Width - Frame, bottom), 5);
        StrokeRect(canvas, new SKRect(Frame + 10, Frame + 10, Width - Frame - 10, bottom - 10), 2);

        // Snowflakes in the corners, inside the inner frame.
        const float inset = 40;
        ChristmasDraw.Snowflake(canvas, Frame + inset, Frame + inset, 16);
        ChristmasDraw.Snowflake(canvas, Width - Frame - inset, Frame + inset, 16);
        ChristmasDraw.Snowflake(canvas, Frame + inset, bottom - inset, 16);
        ChristmasDraw.Snowflake(canvas, Width - Frame - inset, bottom - inset, 16);

        return bottom + BottomPadding;
    }
}
