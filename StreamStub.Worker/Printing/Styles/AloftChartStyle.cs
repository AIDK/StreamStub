using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A chart of the sky, with a dotted course from the printer's island to the streamer's.
public sealed class AloftChartStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("chart", timeZone, hat)
{
    private static readonly SKRect Map = new(26, 26, Width - 26, 700);
    private static readonly SKPoint Compass = new(452, 560);

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        canvas.Save();
        canvas.ClipRect(Map);
        Sea(canvas);
        Course(canvas);
        Island(canvas, 172, 426, 56, Ground.Cobble, 77, size: 1, line: 2.4);
        Island(canvas, 120, 566, 80, Ground.Cobble, 4242, size: 2, depth: .8, line: 2.4);
        Printer(canvas, 120, 580, 116);
        Island(canvas, 372, 306, 106, GroundOf(slip), SeedOf(slip));
        Wanderer(canvas, WandererOf(slip), 372, 332, Fit(172, 148), Hat);
        Prop(canvas, Signpost, 262, 306, 66);
        CompassRose(canvas);
        canvas.Restore();

        Banner(canvas, fonts, "A chart of the upper sky", Title, 36, Middle, 48, 440);
        Banner(canvas, fonts, slip.Name, Title, 44, 372, 424, 300);
        Banner(canvas, fonts, "Printer", Italic, 26, 120, 636, 120);
        var y = Border(canvas) + 24;

        const float left = 18;
        const float textWidth = 334;
        var qrBottom = Qr(canvas, slip.Url, Width - 106, y, 184);
        y = Say(canvas, fonts, "Now sighted aloft", Italic, 28, left, y - 8, SKTextAlign.Left, textWidth) - 6;
        y = Fitted(canvas, fonts.For(Title, slip.Name), slip.Name, y, left, SKTextAlign.Left, textWidth, 50, 28, 1) + 2;
        if (slip.HasGame)
        {
            var game = $"over {slip.Game}";
            y = Fitted(canvas, fonts.For(Title, game), game, y, left, SKTextAlign.Left, textWidth, 32, 22, 2) + 2;
        }

        y = Say(canvas, fonts, $"{slip.Time}, {slip.ShortDate}", Book, 28, left, y, SKTextAlign.Left, textWidth) + 8;
        y = Say(canvas, fonts, slip.ShortUrl, Sans, 23, left, y, SKTextAlign.Left, textWidth);

        return Math.Max(qrBottom, y) + BottomPadding;
    }

    // Bearing lines from the compass, and a few ripples of wind.
    private static void Sea(SKCanvas canvas)
    {
        for (var i = 0; i < 16; i++)
        {
            var angle = i * Math.PI / 8;
            Line(canvas, Svg($"M{Compass.X} {Compass.Y}L{Compass.X + Math.Cos(angle) * 900} {Compass.Y + Math.Sin(angle) * 900}"), 1);
        }

        foreach (var (x, y) in new[] { (96, 200), (500, 200), (290, 650), (76, 330) })
            Line(canvas, Svg($"M{x - 34} {y}q10 -9 20 0t20 0t20 0M{x - 22} {y + 15}q10 -9 20 0t20 0"));
    }

    private static void Course(SKCanvas canvas)
    {
        using var course = Shape("M150 566C300 600 300 480 172 426S130 290 300 316");

        // White underneath, so the bearing lines do not run into the dashes.
        Outline(canvas, course, 13, white: true);
        using var dashes = SKPathEffect.CreateDash([13, 12], 0);
        using var pen = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5, PathEffect = dashes };
        canvas.DrawPath(course, pen);
    }

    private static void CompassRose(SKCanvas canvas)
    {
        Dot(canvas, Compass.X, Compass.Y, 62, Tone.White);
        Ring(canvas, Compass.X, Compass.Y, 58, 3);
        Ring(canvas, Compass.X, Compass.Y, 48, 1.6);
        canvas.Save();
        canvas.RotateDegrees(45, Compass.X, Compass.Y);
        Star(canvas, Compass.X, Compass.Y, 46, Tone.Hatch);
        canvas.Restore();
        Star(canvas, Compass.X, Compass.Y, 72, Tone.Black);
        Dot(canvas, Compass.X, Compass.Y, 8, Tone.White);
    }

    // The black and white scale around the map. Returns its bottom edge.
    private static float Border(SKCanvas canvas)
    {
        const int thickness = 12;
        const int across = 16;
        const int down = 20;
        var outer = SKRect.Inflate(Map, thickness, thickness);
        StrokeRect(canvas, Map, 3);
        StrokeRect(canvas, outer, 3);

        for (var i = 0; i < across; i += 2)
        {
            var x = Map.Left + i * Map.Width / across;
            Fill(canvas, x, outer.Top, Map.Width / across, thickness);
            Fill(canvas, x, Map.Bottom, Map.Width / across, thickness);
        }

        for (var i = 0; i < down; i += 2)
        {
            var y = Map.Top + i * Map.Height / down;
            Fill(canvas, outer.Left, y, thickness, Map.Height / down);
            Fill(canvas, Map.Right, y, thickness, Map.Height / down);
        }

        return outer.Bottom;
    }

    // A label on a ribbon with folded ends.
    private static void Banner(SKCanvas canvas, SlipFonts fonts, string text, SKTypeface face, float size, float x, float top, float maxWidth)
    {
        const float padding = 22;
        var usable = fonts.For(face, text);
        size = SizeFor(usable, text, size, 20, maxWidth - 2 * padding);

        var width = Math.Min(maxWidth, MeasureText(usable, size, text) + 2 * padding);
        var height = size * 1.3f;
        var (left, right, middle, bottom) = (x - width / 2, x + width / 2, top + height / 2, top + height);

        P(canvas, Svg($"M{left + 16} {top + 9}L{left - 20} {top + 9}L{left - 8} {middle + 8}L{left - 20} {bottom + 8}H{left + 16}Z"), Tone.Hatch, 0, 0, 3);
        P(canvas, Svg($"M{right - 16} {top + 9}L{right + 20} {top + 9}L{right + 8} {middle + 8}L{right + 20} {bottom + 8}H{right - 16}Z"), Tone.Hatch, 0, 0, 3);
        P(canvas, Svg($"M{left} {top}H{right}V{bottom}H{left}Z"), Tone.White, 0, 0, 3.4);
        SayCentred(canvas, fonts, text, face, size, 14, x, middle, maxWidth - 16);
    }
}
