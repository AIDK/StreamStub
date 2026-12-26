using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// An arcade cabinet screen: score line, "player ready" banner, a blocky border and a prompt to press start.
public sealed class ArcadeStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin;
    private const float Right = Width - Margin;
    private const float Pad = 22;
    private const float Block = 12;
    private const int QrSize = 190;

    public override string Name => "arcade";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var bold = fonts.Get("Consolas", SKFontStyle.Bold);
        var left = Left + Pad;
        var right = Right - Pad;
        var contentWidth = right - left;
        var centre = Width / 2f;

        var y = Margin + 18f;
        Text(canvas, "1UP", bold, 22, left, y, SKTextAlign.Left);
        Text(canvas, "HI-SCORE", bold, 22, centre, y, SKTextAlign.Center);
        y = Text(canvas, slip.Time.Replace(":", ""), bold, 22, right, y, SKTextAlign.Right) + 16;

        y = BlockRow(canvas, y) + 18;
        y = Text(canvas, "PLAYER 1", bold, 26, centre, y, SKTextAlign.Center, contentWidth) + 2;
        y = Text(canvas, "READY!", bold, 56, centre, y, SKTextAlign.Center, contentWidth) + 14;

        // The name sits between two heavy bands like a selected menu entry.
        var barTop = y;
        var name = slip.Name.ToUpperInvariant();
        var nameFace = fonts.For(bold, name);
        Fill(canvas, left, barTop, contentWidth, 4);
        var barText = Fitted(canvas, nameFace, name, barTop + 14, centre, SKTextAlign.Center, contentWidth - 24, 46, 22, 2);
        Fill(canvas, left, barText + 10, contentWidth, 4);
        y = barText + 24;

        if (slip.HasGame)
        {
            y = Text(canvas, "NOW PLAYING", bold, 22, centre, y, SKTextAlign.Center) + 2;
            y = Fitted(canvas, fonts.For(bold, slip.Game), slip.Game.ToUpperInvariant(), y, centre, SKTextAlign.Center, contentWidth, 30, 18, 2) + 12;
        }

        y = Text(canvas, $"{slip.ShortDate}  {slip.Time}", bold, 22, centre, y, SKTextAlign.Center, contentWidth) + 18;
        y = BlockRow(canvas, y) + 20;

        y = Text(canvas, "PRESS START", bold, 34, centre, y, SKTextAlign.Center, contentWidth) + 10;
        var qrBottom = Qr(canvas, slip.Url, centre, y, QrSize);
        y = qrBottom + 14;
        y = Text(canvas, "INSERT COIN TO WATCH", bold, 22, centre, y, SKTextAlign.Center, contentWidth) + 4;
        y = Text(canvas, "CREDIT 00", bold, 20, centre, y, SKTextAlign.Center) + 14;

        var bottom = BlockRow(canvas, y) + 14;
        StrokeRect(canvas, new SKRect(Left, Margin, Right, bottom), 6);
        return bottom + 3 + BottomPadding;
    }

    // A row of alternating squares, like the pixel border of an old cabinet.
    private static float BlockRow(SKCanvas canvas, float y)
    {
        var x = Left + Pad;
        var end = Right - Pad;
        for (var i = 0; x + Block <= end; i++, x += Block * 1.5f)
        {
            if (i % 2 == 0)
                Fill(canvas, x, y, Block, Block);
            else
                Fill(canvas, x + 3, y + 3, Block - 6, Block - 6);
        }

        return y + Block;
    }
}
