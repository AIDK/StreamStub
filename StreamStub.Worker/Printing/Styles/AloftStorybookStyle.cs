using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A page from a storybook: an illustrated opening, the go-live told as a tale, and the QR code to turn the page.
public sealed class AloftStorybookStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("storybook", timeZone, hat)
{
    private const float Left = 46;
    private const float Right = Width - 46;
    private const float TextSize = 32;

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var y = Say(canvas, fonts, "The story so far", Italic, 30, Middle, 50, SKTextAlign.Center, 440) - 6;
        y = Say(canvas, fonts, $"{slip.Weekday}’s tale", Title, 58, Middle, y, SKTextAlign.Center, 460) + 18;
        Flourish(canvas, y);
        y += 34;

        var picture = new SKRect(Left, y, Left + 222, y + 236);
        Picture(canvas, slip, picture);
        y = Tale(canvas, fonts, slip, picture) + 26;

        var qrBottom = Qr(canvas, slip.Url, Right - 86, y, 172);
        y = Say(canvas, fonts, "Turn the page", Title, 44, Left, y + 6, SKTextAlign.Left, 280) - 4;
        y = Say(canvas, fonts, "and step into the stream", Italic, 27, Left, y, SKTextAlign.Left, 290) + 12;
        y = Say(canvas, fonts, slip.ShortUrl, Sans, 23, Left, y, SKTextAlign.Left, 280) + 4;
        y = Say(canvas, fonts, slip.ShortDate, Sans, 23, Left, y, SKTextAlign.Left, 280);

        var bottom = Math.Max(qrBottom, y) + 32;
        PageEdge(canvas, new SKRect(14, 14, Width - 14, bottom));
        return bottom + 4 + BottomPadding;
    }

    private void Picture(SKCanvas canvas, SlipDetails slip, SKRect box)
    {
        canvas.Save();
        canvas.ClipRect(box);
        Rays(canvas, box.MidX, box.Bottom - 40, 40, 330, 36, .03);
        Cloud(canvas, box.Left + 20, box.Bottom - 8, 150, 60, seed: 4);
        Cloud(canvas, box.Right - 14, box.Bottom - 2, 150, 66, seed: 7);
        Island(canvas, box.MidX, box.Bottom - 16, 170, GroundOf(slip), SeedOf(slip), size: 1);
        Wanderer(canvas, WandererOf(slip), box.MidX, box.Bottom - 10, Fit(184, 150), Hat);
        canvas.Restore();

        StrokeRect(canvas, box, 5);
        StrokeRect(canvas, SKRect.Inflate(box, 7, 7), 2);
    }

    // The text starts beside the picture and carries on below it.
    private static float Tale(SKCanvas canvas, SlipFonts fonts, SlipDetails slip, SKRect picture)
    {
        var x = picture.Right + 26;
        var y = Fitted(canvas, fonts.For(Title, slip.Name), slip.Name, picture.Top - 12, x, SKTextAlign.Left, Right - x, 54, 24, 2);

        var opening = slip.HasGame
            ? $"climbed above the clouds at {slip.Time} and set out for {slip.Game}."
            : $"climbed above the clouds at {slip.Time}, and nobody yet knows where to.";
        var face = fonts.For(Book, opening);

        var beside = Wrap(opening, face, TextSize, Right - x, breakLongWords: true);
        var used = 0;
        while (used < beside.Count && y < picture.Bottom - 30)
            y = Say(canvas, fonts, beside[used++], face, TextSize, x, y, SKTextAlign.Left) - 2;

        y = Math.Max(picture.Bottom + 18, y + 4);
        var rest = string.Join(' ', beside.Skip(used).Append("The lamps are lit, the kettle is on, and there is a place kept for you."));
        foreach (var line in Wrap(rest, face, TextSize, Right - Left, breakLongWords: true))
            y = Say(canvas, fonts, line, face, TextSize, Left, y, SKTextAlign.Left) - 2;

        return y;
    }

    // A double rule with a star in each corner.
    private static void PageEdge(SKCanvas canvas, SKRect page)
    {
        var inner = SKRect.Inflate(page, -10, -10);
        StrokeRect(canvas, page, 5);
        StrokeRect(canvas, inner, 2);

        foreach (var x in new[] { inner.Left, inner.Right })
        {
            foreach (var y in new[] { inner.Top, inner.Bottom })
            {
                Dot(canvas, x, y, 16, Tone.White);
                Ring(canvas, x, y, 14, 3);
                Star(canvas, x, y, 12, Tone.Black);
            }
        }
    }
}
