using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A floating island in a bottle, with the streamer's name on the label.
public sealed class AloftBottleStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("bottle", timeZone, hat)
{
    private const string Glass = "M226 74V148Q226 176 176 194Q58 236 58 348V700Q58 764 122 764H454Q518 764 518 700V348Q518 236 400 194Q350 176 350 148V74Z";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        Cloud(canvas, 76, 128, 170, 62, seed: 5);
        Cloud(canvas, 512, 96, 150, 54, seed: 12);
        foreach (var (x, y0, size) in new[] { (170, 40, 10), (420, 176, 11), (34, 250, 12), (546, 236, 10), (400, 34, 8) })
            Star(canvas, x, y0, size, Tone.Black);

        Bottle(canvas, slip);
        Label(canvas, fonts, slip.Name);

        // The bottle floats on a bank of clouds.
        Cloud(canvas, 60, 786, 220, 76, seed: 3);
        Cloud(canvas, 516, 784, 220, 80, seed: 8);
        Cloud(canvas, 288, 800, 330, 60, seed: 21);

        const float left = 246;
        const float textWidth = 312;
        var y = 846f;
        var qrBottom = Qr(canvas, slip.Url, 122, y, 190);
        y -= 8;
        y = Say(canvas, fonts, slip.HasGame ? "A stream in a bottle from" : "A stream in a bottle", Italic, 30, left, y, SKTextAlign.Left, textWidth) - 2;
        if (slip.HasGame)
        {
            y = Fitted(canvas, fonts.For(Title, slip.Game), slip.Game, y, left, SKTextAlign.Left, textWidth, 42, 26, 2) + 4;
        }

        y = Say(canvas, fonts, $"Uncorked at {slip.Time}", Italic, 28, left, y, SKTextAlign.Left, textWidth) + 2;
        y = Say(canvas, fonts, slip.ShortDate, Italic, 28, left, y, SKTextAlign.Left, textWidth) + 8;
        y = Say(canvas, fonts, slip.ShortUrl, Sans, 23, left, y, SKTextAlign.Left, textWidth);

        return Math.Max(qrBottom, y) + BottomPadding;
    }

    private void Bottle(SKCanvas canvas, SlipDetails slip)
    {
        using var glass = Shape(Glass);
        Paint(canvas, glass, Tone.White);

        canvas.Save();
        canvas.ClipPath(glass, SKClipOperation.Intersect, true);
        Rays(canvas, Middle, 372, 150, 560, 44, .012);
        Cloud(canvas, 116, 330, 150, 52, seed: 7);
        Cloud(canvas, 470, 372, 150, 54, seed: 4);
        Island(canvas, Middle, 480, 116, GroundOf(slip), SeedOf(slip));
        Prop(canvas, Tree, 176, 478, 84);
        Prop(canvas, Crates, 404, 494, 70);
        Wanderer(canvas, WandererOf(slip), Middle, 508, Fit(206, 176), Hat);

        // The glass is thick, so its far side is in shadow and the light runs down the near one.
        P(canvas, "M518 330V700Q518 764 454 764H380Q486 748 492 690V340Q488 270 440 222Q518 260 518 330Z", Tone.Hatch, 0, 0, 0);
        canvas.Restore();

        Line(canvas, "M84 356V560M84 590V620", 13);
        Line(canvas, "M84 356V560M84 590V620", 7, white: true);
        Line(canvas, "M244 96V146", 9);
        Line(canvas, "M244 96V146", 4, white: true);
        Outline(canvas, glass, 7);

        // Cork and lip.
        P(canvas, "M238 18Q288 6 338 18L332 78H244Z", Tone.Dots, 14, 0, 5);
        P(canvas, "M214 70Q288 84 362 70V96Q288 112 214 96Z", Tone.White, 10, 0, 5);
    }

    private static void Label(SKCanvas canvas, SlipFonts fonts, string name)
    {
        P(canvas, "M36 634Q288 660 540 634V722Q288 748 36 722Z", Tone.White, 0, 0, 5);
        Line(canvas, "M46 645Q288 670 530 645M46 712Q288 737 530 712", 2);
        SayCentred(canvas, fonts, name, Title, 58, 24, Middle, 690, 460);
    }
}
