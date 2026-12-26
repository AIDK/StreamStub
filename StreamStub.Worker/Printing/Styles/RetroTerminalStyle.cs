using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A green-screen terminal window: title bar, a few typed commands, the details as output and a QR code.
public sealed class RetroTerminalStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin;
    private const float Right = Width - Margin;
    private const float TitleHeight = 44;
    private const float Pad = 16;
    private const float FontSize = 24;
    private const int QrSize = 200;

    public override string Name => "terminal";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var mono = fonts.Get("Consolas");
        var bold = fonts.Get("Consolas", SKFontStyle.Bold);
        var textLeft = Left + Pad;
        var textWidth = Right - Left - 2 * Pad;

        // Title bar, white on black.
        Fill(canvas, Left, Margin, Right - Left, TitleHeight);
        Text(canvas, "STREAMSTUB.EXE", bold, FontSize, textLeft, Margin + 8, SKTextAlign.Left, 0, inverse: true);
        Text(canvas, "[X]", bold, FontSize, Right - Pad, Margin + 8, SKTextAlign.Right, 0, inverse: true);

        var y = Margin + TitleHeight + 18;
        y = Text(canvas, "C:\\> notify --live", bold, FontSize, textLeft, y, SKTextAlign.Left, textWidth) + 12;
        y = Text(canvas, "Scanning channels... done.", mono, FontSize, textLeft, y, SKTextAlign.Left, textWidth) + 14;

        var name = $"> {slip.Name}";
        y = Fitted(canvas, fonts.For(bold, name), name, y, textLeft, SKTextAlign.Left, textWidth, 44, 22, 2) + 6;
        y = Text(canvas, "  IS NOW LIVE", bold, 30, textLeft, y, SKTextAlign.Left, textWidth) + 14;

        if (slip.HasGame)
        {
            var game = $"game    : {slip.Game}";
            y = Paragraph(canvas, game, fonts.For(mono, game), FontSize, textLeft, y, textWidth, 3, gap: 2);
        }

        y = Text(canvas, $"date    : {slip.ShortDate}", mono, FontSize, textLeft, y, SKTextAlign.Left, textWidth) + 2;
        y = Text(canvas, $"time    : {slip.Time}", mono, FontSize, textLeft, y, SKTextAlign.Left, textWidth) + 2;
        y = Text(canvas, "status  : [##########] ONLINE", mono, FontSize, textLeft, y, SKTextAlign.Left, textWidth) + 16;

        y = Text(canvas, "C:\\> open twitch.tv", bold, FontSize, textLeft, y, SKTextAlign.Left, textWidth) + 14;
        var qrBottom = Qr(canvas, slip.Url, Width / 2f, y, QrSize);
        y = qrBottom + 16;

        // The prompt waits with a block cursor.
        var prompt = "C:\\> ";
        var promptEnd = Text(canvas, prompt, bold, FontSize, textLeft, y, SKTextAlign.Left);
        Fill(canvas, textLeft + MeasureText(bold, FontSize, prompt), y + 2, 14, promptEnd - y - 2);

        var bottom = promptEnd + 16;
        StrokeRect(canvas, new SKRect(Left, Margin, Right, bottom), 4);
        return bottom + 2 + BottomPadding;
    }
}
