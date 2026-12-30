using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// The wanderer crosses the sky on the back of a whale.
public sealed class AloftWhaleStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("whale", timeZone, hat)
{
    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        SayCentred(canvas, fonts, slip.Name, Title, 78, 30, Middle, 54, 530);
        Say(canvas, fonts, "is riding the sky whale", Italic, 34, Middle, 92, SKTextAlign.Center, 500);
        Scene(canvas, slip);

        var y = 706f;
        Flourish(canvas, y);
        y += 32;

        const float left = 22;
        const float textWidth = 324;
        var qrBottom = Qr(canvas, slip.Url, Width - 117, y, 190);
        y -= 6;
        if (slip.HasGame)
        {
            y = Say(canvas, fonts, "Drifting through", Italic, 28, left, y, SKTextAlign.Left, textWidth) - 4;
            y = Fitted(canvas, fonts.For(Title, slip.Game), slip.Game, y, left, SKTextAlign.Left, textWidth, 44, 26, 2) + 6;
        }

        y = Say(canvas, fonts, $"since {slip.Time} on {slip.Weekday}", Italic, 28, left, y, SKTextAlign.Left, textWidth) + 10;
        y = Say(canvas, fonts, slip.ShortUrl, Sans, 23, left, y, SKTextAlign.Left, textWidth);

        return Math.Max(qrBottom, y) + BottomPadding;
    }

    private void Scene(SKCanvas canvas, SlipDetails slip)
    {
        DistantIsland(canvas, 74, 236, 44);
        DistantIsland(canvas, 440, 196, 28);
        Cloud(canvas, 536, 262, 150, 54, seed: 12);
        Cloud(canvas, 40, 370, 150, 56, seed: 5);

        // The tree stands on the far side, so the whale covers its foot.
        Prop(canvas, Tree, 352, 448, 92);
        Whale(canvas);
        Prop(canvas, LanternPost, 112, 452, 76);
        Wanderer(canvas, WandererOf(slip), 250, 424, Fit(214, 184), Hat);

        Cloud(canvas, 70, 646, 260, 88, seed: 3);
        Cloud(canvas, 500, 640, 270, 92, seed: 8);
        Cloud(canvas, 296, 664, 250, 64, seed: 21);
    }

    private static void Whale(SKCanvas canvas)
    {
        // Far flipper, body with the tail raised, pale belly.
        P(canvas, "M150 560Q126 616 74 634Q78 588 104 552Z", Tone.Black, 0);
        P(canvas, "M30 516Q24 420 158 402Q300 386 392 446Q444 476 468 430Q482 400 474 366Q432 364 408 318Q458 308 494 344Q518 302 566 302Q560 356 514 372Q526 470 470 530Q400 604 240 606Q56 606 30 516Z", Tone.Dense, 26, 4, 4);
        P(canvas, "M30 516Q110 552 246 538Q360 526 436 562Q366 606 240 606Q56 606 30 516Z", Tone.White, 14, 0, 4);
        foreach (var (x, top, bend) in new[] { (96, 548, 10), (144, 552, 8), (194, 552, 5), (244, 549, 2), (294, 547, -2), (344, 550, -6) })
            Line(canvas, Svg($"M{x} {top}Q{x + bend} {top + 24} {x + bend * 3} {604 - Math.Abs(x - 220) / 9}"), 2.6);

        // Near flipper, eye and a few stars on its flank.
        P(canvas, "M250 528Q262 610 344 640Q356 576 318 522Q284 506 250 528Z", Tone.Dense, 12, 4, 4);
        Dot(canvas, 98, 498, 13, Tone.White);
        Dot(canvas, 96, 499, 8);
        Dot(canvas, 93, 495, 3, Tone.White);
        Line(canvas, "M78 480Q98 468 118 482", 4, white: true);
        foreach (var (x, y, size) in new[] { (180, 470, 13), (236, 494, 8), (330, 478, 14), (392, 506, 9), (440, 512, 12), (284, 452, 7), (150, 508, 7) })
            Star(canvas, x, y, size, Tone.White);
    }
}
