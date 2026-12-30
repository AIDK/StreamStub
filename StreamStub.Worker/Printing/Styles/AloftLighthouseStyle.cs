using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// The wanderer keeps the lamp of a lighthouse; the time and the day are in its beams and the QR code is a window.
public sealed class AloftLighthouseStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("lighthouse", timeZone, hat)
{
    private const float TowerTop = 300;
    private const float TowerBottom = 800;

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        Cloud(canvas, 66, 392, 170, 60, seed: 4);
        Cloud(canvas, 520, 356, 160, 56, seed: 12);
        DistantIsland(canvas, 70, 590, 44);
        DistantIsland(canvas, 512, 540, 34);

        // Solid beams with the text in white.
        P(canvas, "M200 176L-10 84V312L200 224Z", Tone.Black, 0, 0, 0);
        P(canvas, "M376 176L586 84V312L376 224Z", Tone.Black, 0, 0, 0);
        SayCentred(canvas, fonts, slip.Time, Title, 50, 30, 80, 200, 130, inverse: true);
        SayCentred(canvas, fonts, slip.Weekday, Italic, 28, 18, Width - 78, 200, 124, inverse: true);

        // The rock hangs down into the clouds, never past them into the text.
        canvas.Save();
        canvas.ClipRect(new SKRect(0, 0, Width, 1010));
        Island(canvas, Middle, 806, 158, GroundOf(slip), SeedOf(slip));
        canvas.Restore();
        Tower(canvas);
        Lamp(canvas, slip);
        Prop(canvas, Tree, 112, 812, 88);
        Prop(canvas, Signpost, 470, 822, 74);
        QrWindow(canvas, slip);
        Ribbon(canvas, fonts, slip.Name);

        Cloud(canvas, 40, 1002, 240, 86, seed: 3);
        Cloud(canvas, 540, 1000, 240, 90, seed: 8);
        Cloud(canvas, 290, 1022, 300, 66, seed: 21);

        var y = slip.HasGame ? 1046f : 1062f;
        if (slip.HasGame)
        {
            y = Say(canvas, fonts, "Keeping the light over", Italic, 28, Middle, y, SKTextAlign.Center, 500) - 6;
            y = Fitted(canvas, fonts.For(Title, slip.Game), slip.Game, y, Middle, SKTextAlign.Center, 520, 48, 28, 2) + 2;
        }

        return Say(canvas, fonts, slip.ShortUrl, Sans, 24, Middle, y, SKTextAlign.Center, 540) + BottomPadding;
    }

    private static float HalfWidth(float y) => 88 + (y - TowerTop) / (TowerBottom - TowerTop) * 52;

    // A tapering tower with dark bands at the top and the foot.
    private static void Tower(SKCanvas canvas)
    {
        Band(canvas, TowerTop, TowerBottom + 26, Tone.White, 16);
        Band(canvas, TowerTop, 344, Tone.Dense, 14);
        Band(canvas, 742, TowerBottom + 26, Tone.Dense, 18);

        static void Band(SKCanvas canvas, float top, float bottom, Tone tone, float shadow)
        {
            var (above, below) = (HalfWidth(top), HalfWidth(bottom));
            P(canvas, Svg($"M{Middle - above} {top}H{Middle + above}L{Middle + below} {bottom}Q{Middle} {bottom + 26} {Middle - below} {bottom}Z"), tone, shadow, 3, 5);
        }
    }

    // A domed glass room with the wanderer inside, on a railed gallery.
    private void Lamp(SKCanvas canvas, SlipDetails slip)
    {
        P(canvas, "M196 104H380V284H196Z", Tone.White, 0, 0, 5);
        canvas.Save();
        canvas.ClipRect(new SKRect(198, 60, 378, 282));
        Rays(canvas, Middle, 200, 78, 190, 40, .02);
        canvas.Restore();
        Wanderer(canvas, WandererOf(slip), Middle, 276, Fit(142, 116), Hat, shadow: false);

        P(canvas, "M176 106Q196 44 288 34Q380 44 400 106Z", Tone.Dense, 14, 4, 5);
        P(canvas, Oval(Middle, 24, 11), Tone.White, 3, 0, 4);
        P(canvas, "M168 100H408V116H168Z", Tone.Black, 0, 0, 3);

        Line(canvas, "M160 252H416M176 252V288M212 252V288M250 252V288M288 252V288M326 252V288M364 252V288M400 252V288", 8, white: true);
        Line(canvas, "M160 252H416M176 252V288M212 252V288M250 252V288M288 252V288M326 252V288M364 252V288M400 252V288", 4);
        P(canvas, "M150 284H426L404 306H172Z", Tone.Black, 0, 3, 3);
    }

    private static void QrWindow(SKCanvas canvas, SlipDetails slip)
    {
        var frame = new SKRect(185, 500, 391, 706);
        Dot(canvas, Middle, frame.Top, 103);
        Dot(canvas, Middle, frame.Top, 97, Tone.White);
        Rays(canvas, Middle, frame.Top, 26, 92, 24, .035);
        P(canvas, "M185 500H391V706H185Z", Tone.White, 0, 0, 5);
        Qr(canvas, slip.Url, Middle, 517, 176);
        P(canvas, "M172 704H404V722H172Z", Tone.Black, 0, 0, 3);
    }

    private static void Ribbon(SKCanvas canvas, SlipFonts fonts, string name)
    {
        P(canvas, "M60 368H16L34 402L16 436H92V368Z", Tone.Hatch, 0, 0, 4);
        P(canvas, "M516 368H560L542 402L560 436H484V368Z", Tone.Hatch, 0, 0, 4);
        P(canvas, "M52 350H524V424H52Z", Tone.White, 0, 0, 5);
        SayCentred(canvas, fonts, name, Title, 60, 24, Middle, 387, 448);
    }
}
