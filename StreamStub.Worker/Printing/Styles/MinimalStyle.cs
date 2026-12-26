using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Quiet and airy: plenty of white space, hairline rules, one big name and a small QR code.
public sealed class MinimalStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Inset = 48;
    private const int QrSize = 160;

    public override string Name => "minimal";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var light = fonts.Get("Segoe UI");
        var bold = fonts.Get("Segoe UI", SKFontStyle.Bold);
        var left = Inset;
        var right = Width - Inset;
        var contentWidth = right - left;

        var y = 40f;
        y = Text(canvas, "N O W   L I V E", bold, 20, left, y, SKTextAlign.Left, contentWidth) + 14;
        Fill(canvas, left, y, 56, 3);
        y += 40;

        y = Fitted(canvas, fonts.For(bold, slip.Name), slip.Name, y, left, SKTextAlign.Left, contentWidth, 60, 24, 2) + 8;

        if (slip.HasGame)
            y = Fitted(canvas, fonts.For(light, slip.Game), slip.Game, y, left, SKTextAlign.Left, contentWidth, 28, 18, 2) + 4;

        y += 36;
        Fill(canvas, left, y, contentWidth, 1);
        y += 20;

        y = Text(canvas, $"{slip.ShortDate}  /  {slip.Time}", light, 22, left, y, SKTextAlign.Left, contentWidth) + 28;

        var qrBottom = Qr(canvas, slip.Url, left + QrSize / 2f, y, QrSize);
        var textLeft = left + QrSize + 28;
        var textWidth = right - textLeft;
        var ty = y + 10;
        ty = Text(canvas, "Watch at", light, 20, textLeft, ty, SKTextAlign.Left, textWidth) + 2;
        var link = slip.ShortUrl;
        Fitted(canvas, fonts.For(bold, link), link, ty, textLeft, SKTextAlign.Left, textWidth, 24, 14, 2);

        return qrBottom + 32 + BottomPadding;
    }
}
