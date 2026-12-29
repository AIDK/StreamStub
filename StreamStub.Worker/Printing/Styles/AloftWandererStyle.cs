using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A collectible card of the streamer's wanderer.
public sealed class AloftWandererStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("wanderer", timeZone, hat)
{
    private const float Left = 44;
    private const float Right = Width - 44;

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var y = Say(canvas, fonts, TitleOf(WandererOf(slip)), Italic, 34, Middle, 38, SKTextAlign.Center, 440) + 12;
        Window(canvas, slip, y);

        // The name on a ribbon across the sill.
        P(canvas, "M40 520H8L22 554L8 588H70V520Z", Tone.Hatch, 0, 0, 4);
        P(canvas, "M536 520H568L554 554L568 588H506V520Z", Tone.Hatch, 0, 0, 4);
        P(canvas, "M36 500H540V574H36Z", Tone.Black, 0, 0, 4);
        SayCentred(canvas, fonts, slip.Name, Title, 58, 24, Middle, 537, 476, inverse: true);

        y = 606;
        var qrBottom = Qr(canvas, slip.Url, Right - 82, y + 6, 164);
        if (slip.HasGame)
            y = Row(canvas, fonts, "Wandering in", slip.Game, y, 2);

        y = Row(canvas, fonts, "Took flight", $"{slip.Time}, {slip.DayAndMonth}", y, 1);
        y = Math.Max(y, qrBottom + 8) + 2;
        y = Say(canvas, fonts, slip.ShortUrl, Sans, 24, Middle, y, SKTextAlign.Center, 480) + 22;

        using var frame = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6 };
        canvas.DrawRoundRect(4, 12, Width - 8, y - 12, 30, 30, frame);
        return y + 4 + BottomPadding;
    }

    private static float Row(SKCanvas canvas, SlipFonts fonts, string label, string value, float y, int lines)
    {
        const float left = 40;
        const float textWidth = Right - 176 - left;
        y = Say(canvas, fonts, label, Italic, 25, left, y, SKTextAlign.Left, textWidth) - 5;
        return Fitted(canvas, fonts.For(Title, value), value, y, left, SKTextAlign.Left, textWidth, 36, 24, lines) + 6;
    }

    private void Window(SKCanvas canvas, SlipDetails slip, float top)
    {
        using var arch = Shape(Svg($"M{Left} 520V270Q{Left} {top} {Middle} {top}Q{Right} {top} {Right} 270V520Z"));

        canvas.Save();
        canvas.ClipPath(arch, SKClipOperation.Intersect, true);
        Rays(canvas, Middle, 300, 0, 520, 48, .032);
        Dot(canvas, Middle, 290, 150, Tone.White);
        Ring(canvas, Middle, 290, 150, 4);
        Ring(canvas, Middle, 290, 140, 2);
        Cloud(canvas, 80, 476, 220, 92, seed: 3);
        Cloud(canvas, 500, 470, 220, 98, seed: 8);
        Island(canvas, Middle, 452, 190, GroundOf(slip), SeedOf(slip), size: 2, depth: .6, line: 3.4);
        Wanderer(canvas, WandererOf(slip), Middle, 474, Fit(290, 246), Hat);
        canvas.Restore();

        Outline(canvas, arch, 6);
    }
}
