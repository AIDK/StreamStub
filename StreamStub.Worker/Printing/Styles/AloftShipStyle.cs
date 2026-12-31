using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A sailing ship on the clouds: the name is on the hull and the QR code on the mainsail.
public sealed class AloftShipStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("ship", timeZone, hat)
{
    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        Cloud(canvas, 60, 150, 170, 58, seed: 4);
        Cloud(canvas, 528, 330, 150, 54, seed: 12);
        DistantIsland(canvas, 518, 150, 36);

        // Mast, pennant and rigging.
        Line(canvas, "M296 60L40 590M296 60L540 560", 3);
        Line(canvas, "M296 590V34", 16);
        Line(canvas, "M293 590V38", 4, white: true);
        P(canvas, "M300 34Q350 14 392 34T478 32L456 50L476 72Q430 60 392 74T300 74Z", Tone.Dense, 0, 3, 4);
        P(canvas, Oval(296, 28, 9), Tone.White, 2, 0, 4);

        // Jib and the square mainsail, filled by the wind.
        P(canvas, "M326 128Q470 300 548 540Q430 500 350 512Q392 330 326 128Z", Tone.Dots, 14, 0, 5);
        Line(canvas, "M362 214Q400 260 432 296M376 300Q430 350 474 384M374 398Q450 436 514 462", 2.6);
        P(canvas, "M118 116H392V132H118Z", Tone.Dense, 0, 3, 4);
        P(canvas, "M130 132Q158 250 116 402Q252 374 394 402Q414 250 380 132Z", Tone.White, 13, 0, 5);
        Qr(canvas, slip.Url, 262, 160, 190);
        P(canvas, "M104 396H404V410H104Z", Tone.Dense, 0, 3, 4);
        Line(canvas, "M112 410L96 580M396 410L420 580", 3);

        // The wanderer stands on the raised deck behind the wheel.
        Prop(canvas, Crates, 420, 592, 96);
        Wanderer(canvas, WandererOf(slip), 168, 566, Fit(150, 116), Hat, shadow: false);
        Hull(canvas, fonts, slip);

        Cloud(canvas, 60, 826, 270, 92, seed: 3);
        Cloud(canvas, 512, 820, 270, 96, seed: 8);
        Cloud(canvas, 290, 846, 280, 70, seed: 21);

        var y = 882f;
        if (slip.HasGame)
        {
            y = Say(canvas, fonts, "Under full sail for", Italic, 30, Middle, y, SKTextAlign.Center, 530) - 4;
            y = Fitted(canvas, fonts.For(Title, slip.Game), slip.Game, y, Middle, SKTextAlign.Center, 530, 52, 28, 2) + 4;
        }

        y = Say(canvas, fonts, $"Weighed anchor at {slip.Time}, {slip.DayAndMonth}", Italic, 28, Middle, y, SKTextAlign.Center, 530) + 6;
        return Say(canvas, fonts, slip.ShortUrl, Sans, 24, Middle, y, SKTextAlign.Center, 540) + BottomPadding;
    }

    private static void Hull(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        // Bowsprit, then the hull with the stern raised on the left.
        P(canvas, "M486 596L572 540L576 552L500 616Z", Tone.Dense, 0, 2, 4);
        P(canvas, "M24 552H238V590H440Q500 590 548 570Q540 700 446 790H142Q50 750 24 552Z", Tone.Dense, 20, 4, 5);
        Line(canvas, "M62 720Q240 738 508 716M96 762Q250 776 476 758", 3, white: true);
        P(canvas, "M14 540H246V558H14Z", Tone.White, 4, 0, 4);
        P(canvas, "M238 582H446Q506 580 560 556V574Q506 600 446 600H238Z", Tone.White, 4, 0, 4);

        // A lantern on the stern.
        Prop(canvas, LanternPost, 44, 546, 58);

        P(canvas, "M46 612H520Q520 654 502 690H62Q48 654 46 612Z", Tone.White, 0, 0, 5);
        SayCentred(canvas, fonts, slip.Name, Title, 62, 24, 284, 650, 424);
        foreach (var x in new[] { 176, 240, 304, 368 })
        {
            P(canvas, Oval(x, 740, 13), Tone.White, 0, 0, 4);
            Dot(canvas, x + 2, 742, 7);
        }
    }
}
