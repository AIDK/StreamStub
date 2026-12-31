using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A cuckoo clock: the wanderer comes out of the door, the hands show when the stream started and the QR code is the pendulum.
public sealed class AloftCuckooStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("cuckoo", timeZone, hat)
{
    private const float DialY = 470;

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        Weight(canvas, 118, 850);
        Weight(canvas, 458, 796);
        Line(canvas, "M288 640V772", 12);
        Line(canvas, "M288 640V772", 5, white: true);

        House(canvas);
        Doorway(canvas, slip);
        Dial(canvas, slip);

        P(canvas, "M66 634H18L38 670L18 706H100V634Z", Tone.Hatch, 0, 0, 4);
        P(canvas, "M510 634H558L538 670L558 706H476V634Z", Tone.Hatch, 0, 0, 4);
        P(canvas, "M56 616H520V692H56Z", Tone.White, 0, 0, 5);
        SayCentred(canvas, fonts, slip.Name, Title, 62, 24, Middle, 654, 444);

        // The pendulum bob.
        P(canvas, "M174 772H402V1000H174Z", Tone.Dense, 0, 4, 5);
        P(canvas, "M186 784H390V988H186Z", Tone.White, 0, 0, 4);
        Qr(canvas, slip.Url, Middle, 798, 176);
        foreach (var (x, y) in new[] { (174, 772), (402, 772), (174, 1000), (402, 1000) })
            P(canvas, Oval(x, y, 11), Tone.White, 3, 0, 4);

        var top = 1024f;
        top = Say(canvas, fonts, slip.HasGame ? $"{slip.Time} on {slip.Weekday}, time for" : $"It struck {slip.Time} on {slip.Weekday}", Italic, 30, Middle, top, SKTextAlign.Center, 530) - 4;
        if (slip.HasGame)
            top = Fitted(canvas, fonts.For(Title, slip.Game), slip.Game, top, Middle, SKTextAlign.Center, 530, 50, 28, 2) + 2;

        return Say(canvas, fonts, slip.ShortUrl, Sans, 24, Middle, top + 4, SKTextAlign.Center, 540) + BottomPadding;
    }

    private static void House(SKCanvas canvas)
    {
        P(canvas, "M92 230L288 70L484 230V640H92Z", Tone.White, 0, 0, 5);

        // Boards on the walls, leaving the middle clear.
        foreach (var x in new[] { 118, 146, 430, 458 })
            Line(canvas, Svg($"M{x} {(x < 288 ? 236 - (x - 92) * .8 : 236 - (484 - x) * .8)}V636"), 2.4);

        // A shingled roof with a leafy crest.
        P(canvas, "M288 26L574 262L544 300L288 92L32 300L2 262Z", Tone.Dense, 12, 4, 5);
        for (var i = 1; i < 9; i++)
        {
            double d = i * 30;
            Line(canvas, Svg($"M{288 - d} {30 + d * .826}l4 52M{288 + d} {30 + d * .826}l-4 52"), 3, white: true);
        }

        foreach (var side in new[] { -1, 1 })
        {
            P(canvas, Svg($"M{Middle} 62Q{Middle + side * 26} 20 {Middle + side * 92} 34Q{Middle + side * 74} 74 {Middle} 62Z"), Tone.Dots, 6, 0, 4);
            Line(canvas, Svg($"M{Middle + side * 12} 54Q{Middle + side * 44} 40 {Middle + side * 76} 40"), 2.4);
            P(canvas, Oval(Middle + side * 270, 282, 15), Tone.White, 4, 0, 4);
        }

        P(canvas, Oval(Middle, 44, 17), Tone.White, 4, 0, 4);
        Star(canvas, Middle, 44, 12, Tone.Black);
    }

    private void Doorway(SKCanvas canvas, SlipDetails slip)
    {
        // Open shutters either side of a dark doorway with light behind the wanderer.
        P(canvas, "M190 340V226L150 206V350Z", Tone.Hatch, 0, 3, 4);
        P(canvas, "M386 340V226L426 206V350Z", Tone.Hatch, 0, 3, 4);
        P(canvas, "M190 344V220Q190 128 288 128Q386 128 386 220V344Z", Tone.Black, 0, 0, 5);
        canvas.Save();
        using (var opening = Shape("M196 344V220Q196 134 288 134Q380 134 380 220V344Z"))
            canvas.ClipPath(opening);
        canvas.DrawColor(SKColors.White);
        Rays(canvas, Middle, 262, 30, 180, 36, .045);
        canvas.Restore();
        P(canvas, "M160 336H416L398 360H178Z", Tone.White, 5, 0, 4);
        Wanderer(canvas, WandererOf(slip), Middle, 348, Fit(168, 144), Hat);
    }

    private static void Dial(SKCanvas canvas, SlipDetails slip)
    {
        Dot(canvas, Middle, DialY, 116);
        Dot(canvas, Middle, DialY, 108, Tone.White);
        Ring(canvas, Middle, DialY, 100, 3);
        for (var i = 0; i < 12; i++)
        {
            var angle = i * Math.PI / 6;
            double x = Middle + Math.Sin(angle) * 84, y = DialY - Math.Cos(angle) * 84;
            if (i % 3 == 0)
                Star(canvas, x, y, 16, Tone.Black);
            else
                Dot(canvas, x, y, 5);
        }

        var minutes = slip.Start.Minute;
        Hand(canvas, (slip.Start.Hour % 12 + minutes / 60.0) * Math.PI / 6, 54, 9);
        Hand(canvas, minutes * Math.PI / 30, 82, 6);
        P(canvas, Oval(Middle, DialY, 10), Tone.White, 0, 0, 5);
    }

    private static void Hand(SKCanvas canvas, double angle, double length, double width)
    {
        double x = Math.Sin(angle), y = -Math.Cos(angle);
        var hand = Svg($"M{Middle - x * 16} {DialY - y * 16}L{Middle + x * length} {DialY + y * length}");
        Line(canvas, hand, width + 6, white: true);
        Line(canvas, hand, width);
    }

    // A pine cone on a chain.
    private static void Weight(SKCanvas canvas, float x, float y)
    {
        for (var link = 700f; link < y - 6; link += 15)
        {
            using var ring = Oval(x, link, 4.5, 8);
            Outline(canvas, ring, 3);
        }

        P(canvas, Svg($"M{x} {y - 8}Q{x + 40} {y + 8} {x + 31} {y + 62}Q{x + 20} {y + 104} {x} {y + 116}Q{x - 20} {y + 104} {x - 31} {y + 62}Q{x - 40} {y + 8} {x} {y - 8}Z"), Tone.Dense, 9, 3, 4);
        for (var row = 0; row < 4; row++)
        {
            double top = y + 16 + row * 23, half = 27 - Math.Abs(row - 1) * 4;
            Line(canvas, Svg($"M{x - half} {top}Q{x - half / 2} {top + 18} {x} {top}Q{x + half / 2} {top + 18} {x + half} {top}"), 3, white: true);
        }
    }
}
