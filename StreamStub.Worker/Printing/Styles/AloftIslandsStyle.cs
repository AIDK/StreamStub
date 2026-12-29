using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// The dashboard's scene on paper: the streamer's wanderer on their own floating ground.
public sealed class AloftIslandsStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("islands", timeZone, hat)
{
    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        Scene(canvas, slip);

        var y = Say(canvas, fonts, slip.Name, Title, 84, Middle, 622, SKTextAlign.Center, 540) - 6;
        y = Say(canvas, fonts, "is up in the light.", Title, 40, Middle, y, SKTextAlign.Center, 540) + 20;
        Flourish(canvas, y);
        y += 32;

        var qrBottom = Qr(canvas, slip.Url, 122, y, 190);

        const float left = 246;
        const float textWidth = 312;
        y -= 6;
        if (slip.HasGame)
        {
            y = Say(canvas, fonts, "They rose into", Italic, 28, left, y, SKTextAlign.Left, textWidth) - 4;
            y = Fitted(canvas, fonts.For(Title, slip.Game), slip.Game, y, left, SKTextAlign.Left, textWidth, 42, 26, 2) + 6;
        }

        y = Say(canvas, fonts, $"at {slip.Time} on {slip.Weekday}", Italic, 28, left, y, SKTextAlign.Left, textWidth) + 10;
        y = Say(canvas, fonts, slip.ShortUrl, Sans, 23, left, y, SKTextAlign.Left, textWidth);

        return Math.Max(qrBottom, y) + BottomPadding;
    }

    private void Scene(SKCanvas canvas, SlipDetails slip)
    {
        const float sunX = 440;
        const float sunY = 118;

        // The rays stop behind the clouds, above the text.
        canvas.Save();
        canvas.ClipRect(new SKRect(0, 0, Width, 560));
        Rays(canvas, sunX, sunY, 84, 900, 40, .009);
        canvas.Restore();
        Dot(canvas, sunX, sunY, 74);
        Dot(canvas, sunX, sunY, 66, Tone.White);
        Dot(canvas, sunX, sunY, 58, Tone.Dots);

        DistantIsland(canvas, 74, 92, 48);
        DistantIsland(canvas, 196, 46, 26);
        Cloud(canvas, 90, 190, 190, 70, seed: 5);
        Cloud(canvas, 520, 250, 180, 64, seed: 9);

        Island(canvas, Middle, 356, 142, GroundOf(slip), SeedOf(slip));
        Prop(canvas, Tree, 150, 352, 104);
        Prop(canvas, LanternPost, 432, 366, 76);
        Wanderer(canvas, WandererOf(slip), Middle, 392, 226, Hat);

        Cloud(canvas, 60, 560, 250, 92, seed: 3);
        Cloud(canvas, 520, 566, 250, 96, seed: 8);
        Cloud(canvas, 290, 590, 290, 74, seed: 21);
    }
}
