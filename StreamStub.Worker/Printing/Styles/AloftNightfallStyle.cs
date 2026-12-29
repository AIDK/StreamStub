using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Night over the islands: white on black, the wanderer in a pool of light above the clouds.
public sealed class AloftNightfallStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("nightfall", timeZone, hat)
{
    private const float Horizon = 700;

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        Fill(canvas, 0, 0, Width, Horizon);
        Sky(canvas);

        // The scene once in white, grown by a few dots, so its ink lines stay visible against the night. Then for real.
        using (var white = SKColorFilter.CreateBlendMode(SKColors.White, SKBlendMode.SrcIn))
        using (var flat = SKImageFilter.CreateColorFilter(white))
        using (var grown = SKImageFilter.CreateDilate(4, 4, flat))
        using (var halo = new SKPaint { ImageFilter = grown })
        {
            canvas.SaveLayer(halo);
            Scene(canvas, slip);
            canvas.Restore();
        }

        Scene(canvas, slip);

        var y = Say(canvas, fonts, slip.Name, Title, 74, Middle, 14, SKTextAlign.Center, 530, inverse: true) - 6;
        Say(canvas, fonts, "keeps a lantern lit", Italic, 34, Middle, y, SKTextAlign.Center, 420, inverse: true);

        // A bank of clouds where the night meets the paper.
        for (var i = 0; i < 5; i++)
            Cloud(canvas, 20 + i * 134, Horizon - 6 + i % 2 * 8, 220, 92, seed: 11 + i * 7, inked: false);

        y = Horizon + 20;
        if (slip.HasGame)
        {
            y = Say(canvas, fonts, "Out wandering in", Italic, 28, Middle, y, SKTextAlign.Center, 500) - 4;
            y = Fitted(canvas, fonts.For(Title, slip.Game), slip.Game, y, Middle, SKTextAlign.Center, 520, 50, 28, 2) + 14;
        }

        const float side = 98;
        var beside = y + 50;
        Say(canvas, fonts, slip.Time, Title, 50, side, beside, SKTextAlign.Center, 170);
        Say(canvas, fonts, slip.Weekday, Italic, 28, side, beside + 52, SKTextAlign.Center, 170);
        Say(canvas, fonts, "Follow", Title, 40, Width - side, beside + 8, SKTextAlign.Center, 170);
        Say(canvas, fonts, "the lantern", Italic, 28, Width - side, beside + 52, SKTextAlign.Center, 170);

        y = Qr(canvas, slip.Url, Middle, y, 190) + 14;
        return Say(canvas, fonts, slip.ShortUrl, Sans, 24, Middle, y, SKTextAlign.Center, 540) + BottomPadding;
    }

    private void Scene(SKCanvas canvas, SlipDetails slip)
    {
        Island(canvas, Middle, 480, 128, GroundOf(slip), SeedOf(slip));
        Prop(canvas, LanternPost, 424, 486, 84);
        Prop(canvas, Crates, 168, 492, 74);
        Wanderer(canvas, WandererOf(slip), Middle, 508, 210, Hat);
    }

    // Stars, a crescent moon and a glow of dots that thins outwards.
    private static void Sky(SKCanvas canvas)
    {
        const float glowY = 392;
        var random = Rng(31);
        for (var i = 0; i < 90; i++)
            Dot(canvas, random() * Width, 128 + random() * 440, 1.2 + random() * 1.4, Tone.White);

        foreach (var (x, y, size) in new[] { (60, 170, 13), (520, 240, 12), (40, 330, 9), (356, 172, 9), (540, 420, 10), (210, 190, 8) })
            Star(canvas, x, y, size, Tone.White);

        Dot(canvas, 474, 160, 46, Tone.White);
        Dot(canvas, 452, 146, 42);

        for (var ring = 0; ring < 9; ring++)
        {
            var radius = 118 + ring * 15;
            var count = 62 - ring * 2;
            for (var i = 0; i < count; i++)
            {
                var angle = (i + ring % 2 * .5) * 2 * Math.PI / count;
                Dot(canvas, Middle + Math.Cos(angle) * radius, glowY + Math.Sin(angle) * radius, 3.6 - ring * .32, Tone.White);
            }
        }

        Dot(canvas, Middle, glowY, 108, Tone.White);
    }
}
