using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A notice nailed to the quest board, with strips to tear off along the bottom.
public sealed class AloftNoticeStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("notice", timeZone, hat)
{
    private const int Strips = 8;

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        // The text sets the length of the paper, so it is measured on a canvas that is thrown away.
        using var scrap = new SKBitmap(1, 1);
        using var measure = new SKCanvas(scrap);
        var end = Body(measure, fonts, slip);

        Paper(canvas, end);
        Body(canvas, fonts, slip);
        TearOffs(canvas, fonts, slip, end);
        return end + 322;
    }

    // Planks of the board behind a sheet with worn edges.
    private static void Paper(SKCanvas canvas, float end)
    {
        using (var board = Shape(Svg($"M0 0H{Width}V{end + 40}H0Z")))
            Paint(canvas, board, Tone.Dense);
        for (var y = 58f; y < end; y += 116)
            Line(canvas, Svg($"M0 {y}H{Width}"), 5, white: true);

        var random = Rng(77);
        using var outline = new SKPathBuilder();
        outline.MoveTo(24, 26);
        for (var x = 60f; x < 540; x += 36)
            outline.LineTo(x, 24 + (float)random() * 9);
        for (var y = 26f; y < end; y += 30)
            outline.LineTo(552 - (float)random() * 9, y);
        outline.LineTo(552, end);
        outline.LineTo(24, end);
        for (var y = end - 30; y > 40; y -= 30)
            outline.LineTo(24 + (float)random() * 9, y);
        outline.Close();
        using var sheet = outline.Detach();
        Paint(canvas, sheet, Tone.White);
        Outline(canvas, sheet, 5);

        foreach (var (x, y) in new[] { (54, 58), (522, 58) })
        {
            Dot(canvas, x + 3, y + 4, 12);
            P(canvas, Oval(x, y, 11), Tone.White, 4, 0, 4);
        }
    }

    private float Body(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var y = Say(canvas, fonts, "Quest", Title, 104, Middle, 26, SKTextAlign.Center) - 10;
        y = Say(canvas, fonts, "for any wanderer with an hour to spare", Italic, 27, Middle, y, SKTextAlign.Center, 480) + 16;
        Fill(canvas, 52, y, 472, 5);
        Fill(canvas, 52, y + 9, 472, 2);
        y += 28;

        // Portrait on the left, the task on the right.
        var top = y;
        P(canvas, Oval(150, top + 112, 98, 112), Tone.White, 0, 0, 5);
        canvas.Save();
        using (var frame = Oval(150, top + 112, 94, 108))
            canvas.ClipPath(frame, SKClipOperation.Intersect, true);
        Rays(canvas, 150, top + 120, 40, 160, 32, .05);
        Wanderer(canvas, WandererOf(slip), 150, top + 208, Fit(156, 134), Hat, shadow: false);
        canvas.Restore();

        const float left = 268;
        const float width = 262;
        y = Say(canvas, fonts, "Find", Italic, 34, left, top - 6, SKTextAlign.Left) - 4;
        var name = fonts.For(Title, slip.Name);
        y = Say(canvas, fonts, slip.Name, Title, SizeFor(name, slip.Name, 60, 24, width), left, y, SKTextAlign.Left, width) + 2;
        if (slip.HasGame)
        {
            y = Say(canvas, fonts, "last seen in", Italic, 27, left, y, SKTextAlign.Left, width) - 2;
            y = Fitted(canvas, fonts.For(Title, slip.Game), slip.Game, y, left, SKTextAlign.Left, width, 40, 24, 3) + 4;
        }

        y = Say(canvas, fonts, $"at {slip.Time}, {slip.DayAndMonth}", Italic, 27, left, y, SKTextAlign.Left, width);
        y = Math.Max(y, top + 224) + 22;

        top = y;
        Qr(canvas, slip.Url, 150, top, 190);
        y = Say(canvas, fonts, "Reward", Title, 46, left, top - 8, SKTextAlign.Left) - 2;
        foreach (var line in new[] { "good company,", "a seat by the fire" })
            y = Say(canvas, fonts, line, Italic, 29, left, y, SKTextAlign.Left, width) - 2;
        Seal(canvas, 492, top + 150);
        return top + 224;
    }

    // Wax seal with ribbon ends.
    private static void Seal(SKCanvas canvas, double x, double y)
    {
        P(canvas, Svg($"M{x - 22} {y + 20}L{x - 34} {y + 66}L{x - 14} {y + 56}L{x} {y + 70}L{x + 4} {y + 20}Z"), Tone.Hatch, 0, 0, 4);
        P(canvas, Svg($"M{x + 22} {y + 20}L{x + 36} {y + 62}L{x + 18} {y + 54}L{x + 4} {y + 68}L{x - 2} {y + 20}Z"), Tone.Dots, 0, 0, 4);
        using var builder = new SKPathBuilder();
        for (var i = 0; i < 72; i++)
        {
            var reach = 42 + 3.5 * Math.Sin(i * Math.PI / 36 * 7) + 2 * Math.Sin(i * Math.PI / 36 * 3);
            var point = new SKPoint((float)(x + Math.Cos(i * Math.PI / 36) * reach), (float)(y + Math.Sin(i * Math.PI / 36) * reach));
            if (i == 0)
                builder.MoveTo(point);
            else
                builder.LineTo(point);
        }

        builder.Close();
        P(canvas, builder.Detach(), Tone.Black, 0, 5, 3);
        using var rim = Oval(x, y, 29);
        Outline(canvas, rim, 3, white: true);
        Star(canvas, x, y, 23, Tone.White);
    }

    // One strip has been taken already.
    private static void TearOffs(SKCanvas canvas, SlipFonts fonts, SlipDetails slip, float top)
    {
        const float length = 282;
        const int taken = 5;
        const float strip = 528f / Strips;
        for (var i = 0; i < Strips; i++)
        {
            var left = 24 + i * strip;
            if (i == taken)
            {
                P(canvas, Svg($"M{left} {top - 3}H{left + strip}V{top + 14}L{left + 52} {top + 8}L{left + 38} {top + 22}L{left + 24} {top + 10}L{left + 12} {top + 20}L{left} {top + 12}Z"), Tone.White, 0, 0, 0);
                Line(canvas, Svg($"M{left + strip} {top + 14}L{left + 52} {top + 8}L{left + 38} {top + 22}L{left + 24} {top + 10}L{left + 12} {top + 20}L{left} {top + 12}"), 4);
                continue;
            }

            var sway = new[] { 0, 3, -2, 2, -3, 0, 4, 0 }[i];
            P(canvas, Svg($"M{left} {top}L{left + sway} {top + length}H{left + strip + sway - 1}L{left + strip} {top}Z"), Tone.White, 0, 0, 4);
            canvas.Save();
            canvas.Translate(left + strip / 2 + sway / 2f, top + length / 2);
            canvas.RotateDegrees(-90);
            SayCentred(canvas, fonts, slip.ShortUrl, Sans, 25, 14, 0, 0, length - 22);
            canvas.Restore();
        }

        Dashed(canvas, top, 28, 548, 4);
    }
}
