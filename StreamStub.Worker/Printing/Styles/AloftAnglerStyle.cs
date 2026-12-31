using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// The wanderer fishes over the edge of the island, and the QR code is on the catch.
public sealed class AloftAnglerStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("angler", timeZone, hat)
{
    private const float LineX = 506;

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        Cloud(canvas, 380, 60, 150, 50, seed: 12);
        DistantIsland(canvas, 392, 300, 32);
        Bird(canvas, 330, 130, 1);
        Bird(canvas, 372, 158, .7);

        Island(canvas, 172, 296, 112, GroundOf(slip), SeedOf(slip));
        Prop(canvas, Tree, 66, 300, 100);

        // Rod and line behind the wanderer, who holds the grip.
        Line(canvas, Svg($"M236 268Q400 150 {LineX} 86"), 9);
        Line(canvas, Svg($"M240 264Q400 148 {LineX} 86"), 2.4, white: true);
        Line(canvas, Svg($"M{LineX} 86V700"), 3);
        Wanderer(canvas, WandererOf(slip), 214, 314, Fit(176, 154), Hat);
        P(canvas, Oval(272, 243, 11), Tone.White, 3, 0, 4);

        var y = 492f;
        SayCentred(canvas, fonts, slip.Name, Title, 76, 28, 246, y + 40, 450);
        Say(canvas, fonts, "is fishing off the edge", Italic, 33, 246, y + 78, SKTextAlign.Center, 450);

        // A float on the line.
        P(canvas, Oval(LineX, 584, 13, 19), Tone.White, 3, 0, 4);
        P(canvas, Svg($"M{LineX - 13} 584H{LineX + 13}Q{LineX + 11} 603 {LineX} 603Q{LineX - 11} 603 {LineX - 13} 584Z"), Tone.Black, 0, 0, 2);

        Fish(canvas, slip);
        SmallFish(canvas, 78, 692, 1);
        SmallFish(canvas, 152, 664, .7f);

        Cloud(canvas, 40, 996, 220, 78, seed: 3);
        Cloud(canvas, 536, 992, 230, 84, seed: 8);
        Cloud(canvas, 288, 1012, 320, 62, seed: 21);

        y = 1040;
        y = Say(canvas, fonts, slip.HasGame ? $"Cast at {slip.Time} on {slip.Weekday} into" : $"Line cast at {slip.Time} on {slip.Weekday}", Italic, 28, Middle, y, SKTextAlign.Center, 530);
        if (slip.HasGame)
            y = Fitted(canvas, fonts.For(Title, slip.Game), slip.Game, y - 2, Middle, SKTextAlign.Center, 530, 48, 28, 2);

        return Say(canvas, fonts, slip.ShortUrl, Sans, 24, Middle, y + 6, SKTextAlign.Center, 540) + BottomPadding;
    }

    private static void Bird(SKCanvas canvas, double x, double y, double scale) =>
        Line(canvas, Svg($"M{x - 18 * scale} {y - 6 * scale}Q{x - 8 * scale} {y - 12 * scale} {x} {y}Q{x + 8 * scale} {y - 12 * scale} {x + 18 * scale} {y - 6 * scale}"), 3);

    // It has just taken the hook, which sits in the corner of its mouth.
    private static void Fish(SKCanvas canvas, SlipDetails slip)
    {
        P(canvas, "M96 822Q40 760 10 734Q4 800 34 838Q4 880 14 944Q62 916 100 856Z", Tone.Hatch, 0, 4, 5);
        Line(canvas, "M24 762L76 822M30 838H78M26 918L78 856", 3, white: true);
        P(canvas, "M170 734Q214 664 330 676Q352 700 372 734Z", Tone.Hatch, 0, 4, 5);
        Line(canvas, "M214 722L238 692M262 716L278 686M310 716L318 688", 3, white: true);
        P(canvas, "M226 944Q214 984 176 994Q180 960 176 930Z", Tone.Hatch, 0, 3, 5);

        const string body = "M84 838Q140 712 300 706Q452 706 520 770Q500 782 486 800Q508 808 516 826Q470 952 300 958Q140 958 84 838Z";
        P(canvas, body, Tone.Dots, 18, 0, 5);

        // Scales on the back half.
        canvas.Save();
        using (var clip = Shape(body))
            canvas.ClipPath(clip);
        for (var row = 0; row < 7; row++)
        {
            for (var x = 108 + row % 2 * 17; x < 400; x += 34)
                Line(canvas, Svg($"M{x - 17} {724 + row * 36}a17 17 0 0 0 34 0"), 2.4);
        }

        canvas.Restore();
        P(canvas, "M406 728Q372 836 410 940", Tone.Dots, 0, 0, 0);
        Line(canvas, "M408 726Q374 836 410 938", 5);

        P(canvas, "M188 736H388V936H188Z", Tone.White, 0, 0, 5);
        Qr(canvas, slip.Url, Middle, 748, 176);

        Dot(canvas, 452, 776, 20);
        Dot(canvas, 452, 776, 16, Tone.White);
        Dot(canvas, 455, 777, 9);
        Dot(canvas, 451, 773, 3, Tone.White);
        Line(canvas, "M486 800Q476 806 464 804", 5);
        P(canvas, "M424 850Q452 846 462 868Q446 890 418 886Z", Tone.White, 4, 0, 4);

        Line(canvas, Svg($"M{LineX} 690V812Q{LineX} 834 490 828L484 814"), 4.5);
    }

    private static void SmallFish(SKCanvas canvas, float x, float y, float scale)
    {
        canvas.Save();
        canvas.Translate(x, y);
        canvas.Scale(scale);
        P(canvas, "M-26 0L-48 -16V16Z", Tone.Black, 0, 0, 3);
        P(canvas, "M-32 0Q0 -30 36 0Q0 30 -32 0Z", Tone.White, 6, 0, 4);
        Dot(canvas, 18, -4, 4);
        Line(canvas, "M4 -13Q-3 0 4 13", 3);
        canvas.Restore();
    }
}
