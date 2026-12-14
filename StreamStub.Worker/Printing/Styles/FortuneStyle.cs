using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Fortune-cookie slip: a short prediction in italics, lucky numbers and a QR code to claim it.
public sealed class FortuneStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Frame = Margin;
    private const float Pad = 32;
    private const int QrSize = 190;

    public override string Name => "fortune";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var cl = Frame + Pad;
        var cr = Width - Frame - Pad;
        var cw = cr - cl;
        var centre = Width / 2f;

        var y = Frame + 28;
        y = Text(canvas, "~  FORTUNE  ~", heading, 44, centre, y, SKTextAlign.Center, cw) + 2;
        y = Text(canvas, "your future, as predicted by the stream", italic, 18, centre, y, SKTextAlign.Center, cw) + 12;
        y = Ornament(canvas, centre, y) + 16;

        // The prediction: the streamer's name stands out on its own line.
        var name = slip.Name;
        y = Fitted(canvas, fonts.For(heading, name), name, y, centre, SKTextAlign.Center, cw, 40, 20, 2) + 6;

        var prediction = slip.HasGame
            ? $"has gone live. Great joy awaits those who watch {slip.Game} today."
            : "has gone live. Great joy awaits those who tune in today.";
        y = Paragraph(canvas, prediction, fonts.For(italic, prediction), 28, centre, y, cw, 5, SKTextAlign.Center, 4) + 10;

        y = Ornament(canvas, centre, y) + 14;

        y = Text(canvas, "LUCKY NUMBERS", label, 16, centre, y, SKTextAlign.Center) + 2;
        y = Text(canvas, LuckyNumbers(slip), heading, 30, centre, y, SKTextAlign.Center, cw) + 14;

        y = Qr(canvas, slip.Url, centre, y, QrSize) + 10;
        y = Text(canvas, "SCAN TO CLAIM YOUR FORTUNE", label, 20, centre, y, SKTextAlign.Center, cw) + 6;
        y = Text(canvas, $"{slip.LongDate}  ·  {slip.Time}", italic, 18, centre, y, SKTextAlign.Center, cw) + 24;

        // A thin dashed frame, like the edge of a paper slip.
        DashedRect(canvas, new SKRect(Frame, Frame, Width - Frame, y), 3);
        return y + BottomPadding;
    }

    // Six numbers from 1 to 49 that are the same for the same streamer and start time.
    private static string LuckyNumbers(SlipDetails slip)
    {
        var seed = slip.Start.Year * 1000 + slip.Start.DayOfYear + slip.Start.Hour * 60 + slip.Start.Minute;
        foreach (var ch in slip.Name)
            seed = unchecked(seed * 31 + ch);

        var random = new Random(seed);
        var numbers = new SortedSet<int>();
        while (numbers.Count < 6)
            numbers.Add(random.Next(1, 50));

        return string.Join("  ", numbers.Select(n => n.ToString("00")));
    }

    // A short rule with a diamond in the middle.
    private static float Ornament(SKCanvas canvas, float centre, float y)
    {
        Fill(canvas, centre - 150, y + 8, 120, 2);
        Fill(canvas, centre + 30, y + 8, 120, 2);

        using var diamond = new SKPathBuilder();
        diamond.MoveTo(centre, y);
        diamond.LineTo(centre + 10, y + 9);
        diamond.LineTo(centre, y + 18);
        diamond.LineTo(centre - 10, y + 9);
        diamond.Close();
        using var path = diamond.Detach();
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
        canvas.DrawPath(path, paint);

        return y + 18;
    }

    private static void DashedRect(SKCanvas canvas, SKRect rect, float thickness)
    {
        using var effect = SKPathEffect.CreateDash([14f, 8f], 0);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true, StrokeWidth = thickness, Style = SKPaintStyle.Stroke, PathEffect = effect };
        canvas.DrawRect(rect, paint);
    }
}
