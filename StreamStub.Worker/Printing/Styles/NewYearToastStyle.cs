using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Champagne slip: two flutes clinking, a toast to the streamer and a QR code, inside a double frame.
public sealed class NewYearToastStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Frame = Margin;
    private const float Pad = 36;
    private const int QrSize = 190;

    public override string Name => "newyear-toast";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var width = Width - 2 * (Frame + Pad);
        var centre = Width / 2f;

        var y = NewYearDraw.Toast(canvas, centre, Frame + 32) + 18;
        y = Text(canvas, "CHEERS TO", label, 26, centre, y, SKTextAlign.Center, width) + 2;
        y = Text(canvas, $"{NewYearDraw.Year(slip.Start)}", heading, 80, centre, y, SKTextAlign.Center, width) + 8;
        Dashed(canvas, y, Frame + Pad, Width - Frame - Pad, 2, 6, 6);
        y += 16;

        y = Text(canvas, "Raise a glass to", italic, 24, centre, y, SKTextAlign.Center, width) + 2;
        var name = slip.Name;
        y = Fitted(canvas, fonts.For(heading, name), name, y, centre, SKTextAlign.Center, width, 54, 22, 2) + 4;
        y = Text(canvas, "now live on Twitch", italic, 28, centre, y, SKTextAlign.Center, width) + 10;

        if (slip.HasGame)
            y = Text(canvas, slip.Game, fonts.For(heading, slip.Game), 28, centre, y, SKTextAlign.Center, width) + 10;

        y = Qr(canvas, slip.Url, centre, y + 4, QrSize) + 10;
        y = Text(canvas, "SCAN TO JOIN THE PARTY", label, 20, centre, y, SKTextAlign.Center, width) + 6;
        y = Text(canvas, $"{slip.LongDate}  ·  {slip.Time}", italic, 18, centre, y, SKTextAlign.Center, width) + 26;

        StrokeRect(canvas, new SKRect(Frame, Frame, Width - Frame, y), 5);
        StrokeRect(canvas, new SKRect(Frame + 10, Frame + 10, Width - Frame - 10, y - 10), 2);

        return y + BottomPadding;
    }
}
