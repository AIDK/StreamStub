using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Till receipt: monospaced, dashed rules, one line item, a total and a QR code.
public sealed class ReceiptStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float FontSize = 24;
    private const float Right = Width - Margin;
    private const int QrSize = 220;

    public override string Name => "receipt";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var mono = fonts.Get("Consolas");
        var monoBold = fonts.Get("Consolas", SKFontStyle.Bold);
        var centre = Width / 2f;
        var contentWidth = Width - 2 * Margin;
        var charWidth = MeasureText(mono, FontSize, "M");

        var y = 22f;
        y = Text(canvas, "STREAM STUB STORES", monoBold, 34, centre, y, SKTextAlign.Center, contentWidth) + 2;
        y = Text(canvas, "Tel: 0800-GO-LIVE", mono, 20, centre, y, SKTextAlign.Center) + 10;
        y = Rule(canvas, y);

        y = Row(canvas, "DATE", slip.ShortDate, mono, y);
        y = Row(canvas, "TIME", slip.Time, mono, y);
        y = Row(canvas, "CASHIER", "TWITCH", mono, y) + 4;
        y = Rule(canvas, y);

        y = Row(canvas, "QTY  ITEM", "", mono, y) + 2;

        // The item name wraps in a column that leaves room for the quantity.
        var indent = 5 * charWidth;
        var itemText = $"{slip.Name.ToUpperInvariant()} LIVE BROADCAST";
        var itemFace = fonts.For(monoBold, itemText);
        var lines = Wrap(itemText, itemFace, FontSize, contentWidth - indent, breakLongWords: true).Take(3).ToList();

        Text(canvas, "1 x", monoBold, FontSize, Margin, y, SKTextAlign.Left);
        foreach (var line in lines)
            y = Text(canvas, line, itemFace, FontSize, Margin + indent, y, SKTextAlign.Left) + 1;

        if (slip.HasGame)
        {
            var game = $"GAME: {slip.Game}";
            var gameFace = fonts.For(mono, game);
            foreach (var line in Wrap(game, gameFace, FontSize, contentWidth - indent, breakLongWords: true).Take(2))
                y = Text(canvas, line, gameFace, FontSize, Margin + indent, y, SKTextAlign.Left) + 1;
        }

        y += 8;
        y = Rule(canvas, y);

        y = Row(canvas, "ITEMS", "1", mono, y);
        y = Row(canvas, "VAT (0%)", "0.00", mono, y);
        y = Row(canvas, "TOTAL", "ONE STREAM", monoBold, y);
        y = Row(canvas, "PAID WITH", "YOUR ATTENTION", mono, y) + 4;
        y = Rule(canvas, y);

        y = Text(canvas, "THANK YOU FOR WATCHING", monoBold, 22, centre, y + 4, SKTextAlign.Center, contentWidth) + 14;
        y = Qr(canvas, slip.Url, centre, y, QrSize) + 8;
        y = Text(canvas, "SCAN TO WATCH NOW", mono, 22, centre, y, SKTextAlign.Center, contentWidth) + 10;
        y = Text(canvas, "* * * * * * * * * * * *", mono, 22, centre, y, SKTextAlign.Center, contentWidth);

        return y + BottomPadding;
    }

    private static float Rule(SKCanvas canvas, float y)
    {
        Dashed(canvas, y + 3, Margin, Right, 2, 8, 6);
        return y + 14;
    }

    // A label on the left and a value on the right edge.
    private static float Row(SKCanvas canvas, string label, string value, SKTypeface face, float top)
    {
        var bottom = Text(canvas, label, face, FontSize, Margin, top, SKTextAlign.Left);
        if (value.Length > 0)
            Text(canvas, value, face, FontSize, Right, top, SKTextAlign.Right);

        return bottom + 1;
    }
}
