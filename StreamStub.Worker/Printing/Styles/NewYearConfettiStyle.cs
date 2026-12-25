using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Confetti slip: confetti falling above and below a party invitation to the stream.
public sealed class NewYearConfettiStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin + 8;
    private const float Right = Width - Margin - 8;
    private const int QrSize = 190;

    public override string Name => "newyear-confetti";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var width = Right - Left;
        var centre = Width / 2f;

        NewYearDraw.Confetti(canvas, new SKRect(Left, Margin, Right, 150), 45, seed: 1);

        float y = 164;
        y = Text(canvas, "HELLO", label, 34, centre, y, SKTextAlign.Center, width);
        y = Text(canvas, $"{NewYearDraw.Year(slip.Start)}", heading, 130, centre, y, SKTextAlign.Center, width) + 4;
        y = Text(canvas, "Happy New Year!", italic, 36, centre, y, SKTextAlign.Center, width) + 14;

        Fill(canvas, Left, y, width, 3);
        y += 16;
        y = Text(canvas, "THE PARTY IS AT", label, 18, centre, y, SKTextAlign.Center) + 4;
        var name = slip.Name;
        y = Fitted(canvas, fonts.For(heading, name), name, y, centre, SKTextAlign.Center, width, 54, 22, 2) + 2;
        y = Text(canvas, "live on Twitch now", italic, 28, centre, y, SKTextAlign.Center, width) + 10;

        if (slip.HasGame)
            y = Text(canvas, slip.Game, fonts.For(heading, slip.Game), 28, centre, y, SKTextAlign.Center, width) + 10;

        y = Qr(canvas, slip.Url, centre, y + 4, QrSize) + 10;
        y = Text(canvas, "SCAN TO CELEBRATE", label, 20, centre, y, SKTextAlign.Center, width) + 6;
        y = Text(canvas, $"{slip.LongDate}  ·  {slip.Time}", italic, 18, centre, y, SKTextAlign.Center, width) + 16;

        NewYearDraw.Confetti(canvas, new SKRect(Left, y, Right, y + 100), 45, seed: 2);

        return y + 100 + BottomPadding;
    }
}
