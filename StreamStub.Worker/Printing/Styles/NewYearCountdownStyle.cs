using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Countdown slip: a clock at one minute to midnight, a 3-2-1 countdown that ends on LIVE, then a QR code.
public sealed class NewYearCountdownStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin + 20;
    private const float Right = Width - Margin - 20;
    private const int QrSize = 190;

    public override string Name => "newyear-countdown";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var width = Right - Left;
        var centre = Width / 2f;

        var y = NewYearDraw.Clock(canvas, centre, Margin + 14, 125) + 18;

        // Three numbered boxes, then a black one for LIVE.
        const float box = 68;
        const float gap = 14;
        const float liveBox = 150;
        var x = centre - (3 * box + liveBox + 3 * gap) / 2;
        foreach (var number in new[] { "3", "2", "1" })
        {
            StrokeRect(canvas, new SKRect(x, y, x + box, y + box), 4);
            Text(canvas, number, heading, 44, x + box / 2, y + 8, SKTextAlign.Center);
            x += box + gap;
        }

        Fill(canvas, x, y, liveBox, box);
        Text(canvas, "LIVE!", heading, 38, x + liveBox / 2, y + 12, SKTextAlign.Center, liveBox - 12, inverse: true);
        y += box + 18;

        var name = slip.Name;
        y = Fitted(canvas, fonts.For(heading, name), name, y, centre, SKTextAlign.Center, width, 56, 22, 2) + 2;
        y = Text(canvas, "is streaming on Twitch", italic, 28, centre, y, SKTextAlign.Center, width) + 8;

        if (slip.HasGame)
            y = Text(canvas, slip.Game, fonts.For(heading, slip.Game), 28, centre, y, SKTextAlign.Center, width) + 10;

        Fill(canvas, Left, y, width, 3);
        y += 14;
        y = Text(canvas, $"HAPPY NEW YEAR {NewYearDraw.Year(slip.Start)}", heading, 32, centre, y, SKTextAlign.Center, width) + 12;

        y = Qr(canvas, slip.Url, centre, y + 4, QrSize) + 10;
        y = Text(canvas, "DON'T MISS THE MOMENT", label, 20, centre, y, SKTextAlign.Center, width) + 6;
        y = Text(canvas, $"{slip.LongDate}  ·  {slip.Time}", italic, 18, centre, y, SKTextAlign.Center, width);

        return y + BottomPadding;
    }
}
