using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Airline boarding pass: a black header, big airport-style codes, a row of fields and a tear-off QR stub.
public sealed class BoardingPassStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin;
    private const float Right = Width - Margin;
    private const float Top = Margin;
    private const float Inner = 28;
    private const float HeaderHeight = 58;
    private const float NotchRadius = 18;
    private const int QrSize = 200;

    public override string Name => "boardingpass";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);
        var codes = fonts.Get("Impact");

        var cl = Left + Inner;
        var cr = Right - Inner;
        var cw = cr - cl;
        var centre = Width / 2f;

        // The header bar is clipped to the rounded top corners of the pass.
        canvas.Save();
        canvas.ClipRoundRect(new SKRoundRect(new SKRect(Left, Top, Right, Top + 300), 22, 22), antialias: true);
        Fill(canvas, Left, Top, Right - Left, HeaderHeight);
        canvas.Restore();
        Text(canvas, "STREAM AIRLINES  ·  BOARDING PASS", label, 24, centre, Top + 15, SKTextAlign.Center, cw, inverse: true);

        var y = Top + HeaderHeight + 18;
        y = Text(canvas, "PASSENGER", label, 16, cl, y, SKTextAlign.Left) + 2;
        var name = slip.Name.ToUpperInvariant();
        y = Fitted(canvas, fonts.For(heading, name), name, y, cl, SKTextAlign.Left, cw, 44, 22, 2) + 14;
        Fill(canvas, cl, y, cw, 3);
        y += 16;

        // FROM -> TO with an arrow between the two codes.
        var codesTop = y;
        var codesBottom = Text(canvas, "AFK", codes, 78, cl, codesTop, SKTextAlign.Left);
        Text(canvas, "TTV", codes, 78, cr, codesTop, SKTextAlign.Right);
        var from = MeasureText(codes, 78, "AFK");
        var to = MeasureText(codes, 78, "TTV");
        DrawArrow(canvas, cl + from + 18, cr - to - 18, codesTop + (codesBottom - codesTop) * 0.55f);
        y = codesBottom + 2;
        Text(canvas, "AWAY FROM KEYBOARD", label, 15, cl, y, SKTextAlign.Left);
        y = Text(canvas, "TWITCH", label, 15, cr, y, SKTextAlign.Right) + 16;

        y = TwoFields(canvas, "DATE", slip.ShortDate, "BOARDING", slip.Time, label, heading, cl, cr, y);
        y = ThreeFields(canvas, ("FLIGHT", $"LV{slip.Start:HHmm}"), ("GATE", "CHAT"), ("SEAT", "1A"), label, heading, cl, cr, y);

        if (slip.HasGame)
        {
            Text(canvas, "NOW PLAYING", label, 16, cl, y, SKTextAlign.Left);
            y = Text(canvas, slip.Game, fonts.For(heading, slip.Game), 28, cl, y + 20, SKTextAlign.Left, cw) + 14;
        }

        var perforation = y + 4;
        Dashed(canvas, perforation, Left + NotchRadius + 4, Right - NotchRadius - 4, 3, 12, 9);

        y = perforation + 20;
        y = Text(canvas, "SCAN TO BOARD", label, 24, centre, y, SKTextAlign.Center, cw) + 10;
        y = Qr(canvas, slip.Url, centre, y, QrSize) + 10;
        y = Text(canvas, "THANK YOU FOR FLYING STREAM AIRLINES", label, 14, centre, y, SKTextAlign.Center, cw);

        var bottom = y + 22;

        using var outlineBuilder = new SKPathBuilder();
        outlineBuilder.AddRoundRect(new SKRect(Left, Top, Right, bottom), 22, 22);
        using var outline = outlineBuilder.Detach();
        using var notchBuilder = new SKPathBuilder();
        notchBuilder.AddCircle(Left, perforation, NotchRadius);
        notchBuilder.AddCircle(Right, perforation, NotchRadius);
        using var notches = notchBuilder.Detach();
        using var pass = outline.Op(notches, SKPathOp.Difference) ?? outline;
        Stroke(canvas, pass, 4);

        return bottom + 2 + BottomPadding;
    }

    private static float TwoFields(SKCanvas canvas, string leftLabel, string leftValue, string rightLabel, string rightValue, SKTypeface label, SKTypeface value, float cl, float cr, float top)
    {
        Text(canvas, leftLabel, label, 16, cl, top, SKTextAlign.Left);
        var y = Text(canvas, rightLabel, label, 16, cr, top, SKTextAlign.Right) + 1;
        var bottom = Text(canvas, leftValue, value, 28, cl, y, SKTextAlign.Left, cr - cl - 130);
        Text(canvas, rightValue, value, 28, cr, y, SKTextAlign.Right);
        return bottom + 14;
    }

    private static float ThreeFields(SKCanvas canvas, (string Label, string Value) first, (string Label, string Value) second, (string Label, string Value) third, SKTypeface label, SKTypeface value, float cl, float cr, float top)
    {
        var centre = (cl + cr) / 2f;
        Text(canvas, first.Label, label, 16, cl, top, SKTextAlign.Left);
        Text(canvas, second.Label, label, 16, centre, top, SKTextAlign.Center);
        var y = Text(canvas, third.Label, label, 16, cr, top, SKTextAlign.Right) + 1;

        var bottom = Text(canvas, first.Value, value, 28, cl, y, SKTextAlign.Left);
        Text(canvas, second.Value, value, 28, centre, y, SKTextAlign.Center);
        Text(canvas, third.Value, value, 28, cr, y, SKTextAlign.Right);
        return bottom + 14;
    }

    private static void DrawArrow(SKCanvas canvas, float from, float to, float y)
    {
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true, StrokeWidth = 5, Style = SKPaintStyle.Stroke };
        canvas.DrawLine(from, y, to - 12, y, paint);

        using var head = new SKPathBuilder();
        head.MoveTo(to, y);
        head.LineTo(to - 20, y - 12);
        head.LineTo(to - 20, y + 12);
        head.Close();
        using var path = head.Detach();
        using var fill = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
        canvas.DrawPath(path, fill);
    }
}
