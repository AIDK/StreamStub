using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Gift-tag slip: a bow and string over a cut-corner tag that reads To / From, with the stream as the present.
public sealed class ChristmasGiftTagStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin + 8;
    private const float Right = Width - Margin - 8;
    private const float Chamfer = 56;
    private const float Inner = 30;
    private const int QrSize = 190;

    public override string Name => "xmas-gift";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var centre = Width / 2f;
        var cl = Left + Inner;
        var cr = Right - Inner;
        var cw = cr - cl;

        // The tag's top edge sits where the string ends.
        var bowY = Margin + 30;
        var tagTop = ChristmasDraw.Bow(canvas, centre, bowY, 30);

        var y = tagTop + 46;
        y = Text(canvas, "TO:  YOU", heading, 40, centre, y, SKTextAlign.Center, cw) + 6;
        Dashed(canvas, y, cl, cr, 2, 6, 6);
        y += 14;

        var name = slip.Name;
        y = Text(canvas, "FROM:", label, 20, centre, y, SKTextAlign.Center) + 2;
        y = Fitted(canvas, fonts.For(heading, name), name, y, centre, SKTextAlign.Center, cw, 54, 22, 2) + 8;
        y = Text(canvas, "Your Christmas present:", italic, 24, centre, y, SKTextAlign.Center, cw) + 2;
        y = Text(canvas, "a live stream!", italic, 24, centre, y, SKTextAlign.Center, cw) + 10;

        if (slip.HasGame)
        {
            y = Text(canvas, "UNWRAP IT WITH", label, 16, centre, y, SKTextAlign.Center) + 2;
            y = Text(canvas, slip.Game, fonts.For(heading, slip.Game), 28, centre, y, SKTextAlign.Center, cw) + 12;
        }

        y = Qr(canvas, slip.Url, centre, y + 4, QrSize) + 10;
        y = Text(canvas, "OPEN ME NOW", label, 22, centre, y, SKTextAlign.Center, cw) + 6;
        y = Text(canvas, $"{slip.ShortDate}  ·  {slip.Time}", italic, 18, centre, y, SKTextAlign.Center, cw) + 24;

        var bottom = y;

        // Tag outline with the two top corners cut off, and a punched hole for the string.
        using var builder = new SKPathBuilder();
        builder.MoveTo(Left + Chamfer, tagTop);
        builder.LineTo(Right - Chamfer, tagTop);
        builder.LineTo(Right, tagTop + Chamfer);
        builder.LineTo(Right, bottom);
        builder.LineTo(Left, bottom);
        builder.LineTo(Left, tagTop + Chamfer);
        builder.Close();
        using var tag = builder.Detach();
        Stroke(canvas, tag, 5);
        ChristmasDraw.Hole(canvas, centre, tagTop + 18, 9);

        return bottom + 2 + BottomPadding;
    }
}
