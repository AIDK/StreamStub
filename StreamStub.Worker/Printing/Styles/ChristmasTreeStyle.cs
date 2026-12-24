using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Christmas tree slip: a decorated tree under the greeting, then the stream and a QR code.
public sealed class ChristmasTreeStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin + 20;
    private const float Right = Width - Margin - 20;
    private const int QrSize = 190;

    public override string Name => "xmas-tree";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var width = Right - Left;
        var centre = Width / 2f;

        float y = Margin + 18;
        y = Text(canvas, "MERRY CHRISTMAS", heading, 44, centre, y, SKTextAlign.Center, width) + 8;
        y = ChristmasDraw.SnowRow(canvas, y, Left + 10, Right - 10, 7, 14) + 6;
        y = ChristmasDraw.Tree(canvas, centre, y) + 18;

        Fill(canvas, Left, y, width, 3);
        y += 16;

        y = Text(canvas, "A PRESENT FOR YOU:", label, 18, centre, y, SKTextAlign.Center) + 4;
        var name = slip.Name;
        y = Fitted(canvas, fonts.For(heading, name), name, y, centre, SKTextAlign.Center, width, 54, 22, 2) + 2;
        y = Text(canvas, "is live on Twitch!", italic, 28, centre, y, SKTextAlign.Center, width) + 10;

        if (slip.HasGame)
            y = Text(canvas, slip.Game, fonts.For(heading, slip.Game), 28, centre, y, SKTextAlign.Center, width) + 10;

        y = Qr(canvas, slip.Url, centre, y + 4, QrSize) + 10;
        y = Text(canvas, "SCAN TO UNWRAP THE STREAM", label, 20, centre, y, SKTextAlign.Center, width) + 6;
        y = Text(canvas, $"{slip.LongDate}  ·  {slip.Time}", italic, 18, centre, y, SKTextAlign.Center, width) + 12;
        ChristmasDraw.SnowRow(canvas, y, Left + 10, Right - 10, 7, 14);

        return y + 28 + BottomPadding;
    }
}
