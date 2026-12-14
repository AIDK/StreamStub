using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Admission ticket: the show on top, a perforated line with notches, and a tear-off stub carrying the QR code.
public sealed class TicketStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin;
    private const float Right = Width - Margin;
    private const float Top = Margin;
    private const float Inner = 28;
    private const float NotchRadius = 18;
    private const int QrSize = 190;

    public override string Name => "ticket";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var contentLeft = Left + Inner;
        var contentRight = Right - Inner;
        var contentWidth = contentRight - contentLeft;
        var centre = Width / 2f;

        var y = Top + 22;
        y = Text(canvas, "ADMIT ONE", heading, 34, centre, y, SKTextAlign.Center, contentWidth) + 2;
        y = Text(canvas, "THE STREAM TIMES PRESENTS", label, 18, centre, y, SKTextAlign.Center, contentWidth) + 12;
        Fill(canvas, contentLeft, y, contentWidth, 3);
        y += 18;

        var name = slip.Name.ToUpperInvariant();
        y = Fitted(canvas, fonts.For(heading, name), name, y, centre, SKTextAlign.Center, contentWidth, 64, 22, 2) + 4;
        y = Text(canvas, "LIVE ON TWITCH", fonts.Get("Georgia", SKFontStyle.Italic), 26, centre, y, SKTextAlign.Center, contentWidth) + 16;

        if (slip.HasGame)
        {
            y = Text(canvas, "NOW SHOWING", label, 18, centre, y, SKTextAlign.Center) + 2;
            y = Text(canvas, slip.Game, fonts.For(heading, slip.Game), 30, centre, y, SKTextAlign.Center, contentWidth) + 16;
        }

        // Date on the left, time on the right, each with a small caption.
        var captionY = y;
        Text(canvas, "DATE", label, 18, contentLeft, captionY, SKTextAlign.Left);
        var valueY = Text(canvas, "DOORS", label, 18, contentRight, captionY, SKTextAlign.Right) + 2;
        var rowBottom = Text(canvas, slip.ShortDate, heading, 28, contentLeft, valueY, SKTextAlign.Left, contentWidth - 130);
        Text(canvas, slip.Time, heading, 28, contentRight, valueY, SKTextAlign.Right);
        y = rowBottom + 22;

        // The tear-off line sits between the two halves.
        var perforation = y;
        Dashed(canvas, perforation, Left + NotchRadius + 4, Right - NotchRadius - 4, 3, 12, 9);
        y = perforation + 28;

        var qrBottom = Qr(canvas, slip.Url, contentLeft + QrSize / 2f, y, QrSize);

        var stubCentre = (contentLeft + QrSize + 24 + contentRight) / 2f;
        var stubWidth = contentRight - (contentLeft + QrSize + 24);
        var stubY = y + 26;
        stubY = Text(canvas, "SCAN TO", label, 26, stubCentre, stubY, SKTextAlign.Center, stubWidth);
        stubY = Text(canvas, "WATCH LIVE", label, 26, stubCentre, stubY, SKTextAlign.Center, stubWidth) + 14;
        stubY = Text(canvas, $"No. {slip.Start:ddHHmm}", italic, 24, stubCentre, stubY, SKTextAlign.Center, stubWidth) + 2;
        Text(canvas, "KEEP THIS STUB", label, 16, stubCentre, stubY, SKTextAlign.Center, stubWidth);

        var bottom = qrBottom + 26;

        // The outline is the ticket shape with a bite taken out of each side at the perforation.
        using var outlineBuilder = new SKPathBuilder();
        outlineBuilder.AddRoundRect(new SKRect(Left, Top, Right, bottom), 22, 22);
        using var outline = outlineBuilder.Detach();
        using var notchBuilder = new SKPathBuilder();
        notchBuilder.AddCircle(Left, perforation, NotchRadius);
        notchBuilder.AddCircle(Right, perforation, NotchRadius);
        using var notches = notchBuilder.Detach();
        using var ticket = outline.Op(notches, SKPathOp.Difference) ?? outline;
        Stroke(canvas, ticket, 4);

        return bottom + 2 + BottomPadding;
    }
}
