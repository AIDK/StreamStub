using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Fireworks slip: bursts over the new year, then the stream on a black banner and a QR code.
public sealed class NewYearFireworksStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin + 8;
    private const float Right = Width - Margin - 8;
    private const int QrSize = 190;

    public override string Name => "newyear-fireworks";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var width = Right - Left;
        var centre = Width / 2f;

        NewYearDraw.Firework(canvas, centre, 112, 88, 20);
        NewYearDraw.Firework(canvas, Left + 68, 82, 58);
        NewYearDraw.Firework(canvas, Right - 68, 92, 66);
        NewYearDraw.Firework(canvas, Left + 118, 194, 36, 12);
        NewYearDraw.Firework(canvas, Right - 122, 200, 32, 12);

        float y = 240;
        y = Text(canvas, "HAPPY NEW YEAR", heading, 46, centre, y, SKTextAlign.Center, width) + 2;
        y = Text(canvas, $"{NewYearDraw.Year(slip.Start)}", heading, 96, centre, y, SKTextAlign.Center, width) + 8;

        // White on black for the streamer's name.
        const float bannerHeight = 86;
        Fill(canvas, Left, y, width, bannerHeight);
        var name = slip.Name;
        Fitted(canvas, fonts.For(heading, name), name, y + 14, centre, SKTextAlign.Center, width - 30, 50, 22, 1, inverse: true);
        y += bannerHeight + 12;

        y = Text(canvas, "is lighting up Twitch!", italic, 28, centre, y, SKTextAlign.Center, width) + 10;
        if (slip.HasGame)
            y = Text(canvas, slip.Game, fonts.For(heading, slip.Game), 28, centre, y, SKTextAlign.Center, width) + 10;

        y = Qr(canvas, slip.Url, centre, y + 4, QrSize) + 10;
        y = Text(canvas, "SCAN FOR THE SHOW", label, 20, centre, y, SKTextAlign.Center, width) + 6;
        y = Text(canvas, $"{slip.LongDate}  ·  {slip.Time}", italic, 18, centre, y, SKTextAlign.Center, width);

        return y + BottomPadding;
    }
}
