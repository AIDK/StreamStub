using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A steam train on a viaduct above the clouds. The slip is printed sideways: turn it to read it.
public sealed class AloftExpressStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("express", timeZone, hat)
{
    private const float Length = 1130;
    private const float Rail = 424;

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        canvas.Save();
        canvas.Translate(Width, 0);
        canvas.RotateDegrees(90);
        canvas.ClipRect(new SKRect(0, 0, Length, Width));

        DistantIsland(canvas, 1088, 96, 34);
        Smoke(canvas);
        Viaduct(canvas);
        Coach(canvas, fonts, slip);
        Tender(canvas, slip);
        Engine(canvas);
        Van(canvas, slip);
        Heading(canvas, fonts, slip);

        Cloud(canvas, 70, 548, 260, 84, seed: 3);
        Cloud(canvas, 420, 560, 300, 70, seed: 8);
        Cloud(canvas, 770, 552, 280, 80, seed: 21);
        Cloud(canvas, 1070, 548, 240, 86, seed: 14);
        canvas.Restore();

        // A blank end, so the cutter does not go through the picture.
        return Length + BottomPadding;
    }

    private static void Heading(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        const float left = 34;
        const float width = 660;
        var y = Say(canvas, fonts, $"The {slip.Time} Sky Express", Title, 58, left, 8, SKTextAlign.Left, width) - 4;
        var destination = slip.HasGame ? $"{slip.Weekday} service to {slip.Game}" : $"{slip.Weekday} service, all stops";
        var face = fonts.For(Italic, destination);
        var size = SizeFor(face, destination, 34, 26, width);

        // Two lines only fit above the roofs in the smallest size.
        if (MeasureText(face, size, destination) > width)
            size = 24;
        Fitted(canvas, face, destination, y, left, SKTextAlign.Left, width, size, 24, 2);
    }

    private static void Smoke(SKCanvas canvas)
    {
        Cloud(canvas, 1016, 128, 62, 46, seed: 5);
        Cloud(canvas, 948, 98, 110, 66, seed: 9);
        Cloud(canvas, 836, 62, 150, 78, seed: 17);
    }

    private static void Viaduct(SKCanvas canvas)
    {
        using var arches = Shape(string.Concat(Enumerable.Range(0, 7).Select(i => Svg($"M{16 + i * 163} 600V520Q{16 + i * 163} 470 {76 + i * 163} 470Q{136 + i * 163} 470 {136 + i * 163} 520V600Z"))));
        using var builder = new SKPathBuilder { FillType = SKPathFillType.EvenOdd };
        builder.AddRect(new SKRect(-10, Rail + 12, Length + 10, 600));
        builder.AddPath(arches);
        P(canvas, builder.Detach(), Tone.Dots, 0, 0, 5);
        for (var i = 0; i < 7; i++)
        {
            double x = 76 + i * 163;
            Line(canvas, Svg($"M{x - 74} 600V520Q{x - 74} 456 {x} 456Q{x + 74} 456 {x + 74} 520V600"), 3);
            P(canvas, Svg($"M{x - 11} 474L{x - 15} 448H{x + 15}L{x + 11} 474Z"), Tone.White, 0, 0, 4);
        }

        P(canvas, Svg($"M-10 {Rail + 6}H{Length + 10}V{Rail + 20}H-10Z"), Tone.Black, 0, 0, 0);
        for (var x = 10f; x < Length; x += 26)
            Fill(canvas, x, Rail + 1, 13, 6);
        Fill(canvas, 0, Rail - 3, Length, 5);
    }

    private static void Wheel(SKCanvas canvas, double x, double radius)
    {
        var y = Rail - 3 - radius;
        P(canvas, Oval(x, y, radius), Tone.Black, 0, 0, 3);
        P(canvas, Oval(x, y, radius - 6), Tone.White, 0, 0, 0);
        for (var i = 0; i < 4; i++)
        {
            var angle = i * Math.PI / 4 + .3;
            Line(canvas, Svg($"M{x - Math.Cos(angle) * (radius - 5)} {y - Math.Sin(angle) * (radius - 5)}L{x + Math.Cos(angle) * (radius - 5)} {y + Math.Sin(angle) * (radius - 5)}"), 3);
        }

        Dot(canvas, x, y, radius * .28);
    }

    // The QR code is painted on the side of the last van.
    private static void Van(SKCanvas canvas, SlipDetails slip)
    {
        Line(canvas, "M258 378H300", 8);
        P(canvas, "M30 174H260V392H30Z", Tone.White, 0, 0, 5);
        P(canvas, "M18 176Q24 156 60 154H230Q266 156 272 176Z", Tone.Dense, 0, 3, 5);
        Qr(canvas, slip.Url, 145, 186, 190);
        P(canvas, "M26 382H264V398H26Z", Tone.Dense, 0, 0, 4);
        Wheel(canvas, 82, 21);
        Wheel(canvas, 208, 21);
    }

    private static void Coach(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        Line(canvas, "M700 378H760", 8);
        P(canvas, "M296 188H706V392H296Z", Tone.Dense, 0, 4, 5);
        P(canvas, "M282 190Q290 168 330 166H672Q712 168 720 190Z", Tone.Dense, 0, 3, 5);
        for (var i = 0; i < 6; i++)
            P(canvas, Svg($"M{316 + i * 63} 250V218Q{316 + i * 63} 204 {330 + i * 63} 204H{352 + i * 63}Q{366 + i * 63} 204 {366 + i * 63} 218V250Z"), Tone.White, 6, 0, 4);

        P(canvas, "M308 264H694V366H308Z", Tone.White, 0, 0, 4);
        SayCentred(canvas, fonts, slip.Name, Title, 64, 26, 501, 302, 366);
        SayCentred(canvas, fonts, slip.ShortUrl, Sans, 23, 14, 501, 346, 366);
        P(canvas, "M292 382H710V398H292Z", Tone.Dense, 0, 0, 4);
        foreach (var x in new[] { 344, 400, 602, 658 })
            Wheel(canvas, x, 21);
    }

    private void Tender(SKCanvas canvas, SlipDetails slip)
    {
        Wanderer(canvas, WandererOf(slip), 806, 345, Fit(140, 120), Hat, shadow: false);
        P(canvas, "M736 320H874V392H746Z", Tone.Dots, 10, 0, 5);
        P(canvas, "M728 312H880V328H728Z", Tone.Dense, 0, 0, 4);
        Star(canvas, 806, 354, 20, Tone.White);
        Star(canvas, 806, 354, 15, Tone.Black);
        Wheel(canvas, 776, 23);
        Wheel(canvas, 838, 23);
    }

    private static void Engine(SKCanvas canvas)
    {
        Line(canvas, "M870 380H900", 8);

        // Chimney, dome, boiler and cab.
        P(canvas, "M1010 262V206L996 178H1050L1036 206V262Z", Tone.Dense, 8, 3, 5);
        P(canvas, "M990 168H1056V182H990Z", Tone.Black, 0, 3, 3);
        P(canvas, "M952 264V240Q954 222 970 222Q986 222 988 240V264Z", Tone.White, 6, 0, 4);
        P(canvas, "M930 256H1052Q1080 262 1080 306Q1080 350 1052 356H930Z", Tone.Dense, 16, 5, 5);
        Line(canvas, "M968 260V352M1010 260V352", 4, white: true);
        P(canvas, "M886 196H946V384H886Z", Tone.Hatch, 0, 3, 5);
        P(canvas, "M898 218H934V262H898Z", Tone.White, 6, 0, 4);
        P(canvas, "M872 180H960V198H872Z", Tone.Black, 0, 3, 4);
        P(canvas, Oval(1086, 290, 14, 17), Tone.White, 4, 0, 4);
        P(canvas, "M884 366H1084V384H884Z", Tone.White, 0, 0, 4);
        P(canvas, "M1070 372L1118 420H1070Z", Tone.Dense, 0, 3, 4);
        Wheel(canvas, 924, 34);
        Wheel(canvas, 1000, 34);
        Wheel(canvas, 1056, 22);
        Line(canvas, "M924 398L1000 398L1050 380", 8);
        Line(canvas, "M924 398L1000 398L1050 380", 2.4, white: true);
    }
}
