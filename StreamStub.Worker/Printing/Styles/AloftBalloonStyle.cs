using SkiaSharp;
using static StreamStub.Worker.Printing.AloftArt;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// The wanderer leaves in a hot air balloon, with the QR code hanging below as cargo.
public sealed class AloftBalloonStyle(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) : AloftStyle("balloon", timeZone, hat)
{
    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        DistantIsland(canvas, 60, 420, 44);
        DistantIsland(canvas, 528, 90, 34);
        Cloud(canvas, 60, 96, 170, 60, seed: 4);
        Cloud(canvas, 530, 440, 190, 72, seed: 12);

        Balloon(canvas);
        SayCentred(canvas, fonts, slip.Name, Title, 70, 30, Middle, 229, 440);
        Say(canvas, fonts, "has taken flight", Italic, 30, Middle, 262, SKTextAlign.Center, 400);
        Basket(canvas, slip);
        var y = Cargo(canvas, slip) + 18;

        const float side = 84;
        Say(canvas, fonts, slip.Time, Title, 54, side, 830, SKTextAlign.Center, 150);
        Say(canvas, fonts, slip.Weekday, Italic, 27, side, 886, SKTextAlign.Center, 150);
        Say(canvas, fonts, "Scan", Title, 46, Width - side, 834, SKTextAlign.Center, 150);
        Say(canvas, fonts, "the cargo", Italic, 27, Width - side, 886, SKTextAlign.Center, 150);

        if (slip.HasGame)
        {
            y = Say(canvas, fonts, "Bound for", Italic, 28, Middle, y, SKTextAlign.Center, 500) - 6;
            y = Fitted(canvas, fonts.For(Title, slip.Game), slip.Game, y, Middle, SKTextAlign.Center, 520, 48, 28, 2) + 2;
        }

        return Say(canvas, fonts, slip.ShortUrl, Sans, 24, Middle, y, SKTextAlign.Center, 540) + BottomPadding;
    }

    // Striped cloth with a plain band for the name.
    private static void Balloon(SKCanvas canvas)
    {
        using var cloth = Shape("M288 14C446 14 536 112 536 222C536 330 420 392 352 462H224C156 392 40 330 40 222C40 112 130 14 288 14Z");
        Paint(canvas, cloth, Tone.White);

        canvas.Save();
        canvas.ClipPath(cloth, SKClipOperation.Intersect, true);
        P(canvas, "M288 14C150 60 130 330 254 462H224C156 392 40 330 40 222C40 112 130 14 288 14Z", Tone.Dots, 0, 0, 3);
        P(canvas, "M288 14C426 60 446 330 322 462H352C420 392 536 330 536 222C536 112 446 14 288 14Z", Tone.Dense, 0, 0, 3);
        P(canvas, "M288 14C226 70 226 360 274 462H302C350 360 350 70 288 14Z", Tone.Hatch, 0, 0, 3);
        P(canvas, "M0 150Q288 204 576 150V296Q288 350 0 296Z", Tone.White, 0, 0, 5);
        Line(canvas, "M0 162Q288 216 576 162M0 284Q288 338 576 284", 2);
        canvas.Restore();

        Outline(canvas, cloth, 6);
    }

    private void Basket(SKCanvas canvas, SlipDetails slip)
    {
        Line(canvas, "M228 464L212 640M348 464L364 640M258 464L250 640M318 464L326 640", 3.4);
        P(canvas, "M222 456H354V472H222Z", Tone.Black, 0, 0, 3);

        // Only the part of the passenger above the rim shows.
        canvas.Save();
        canvas.ClipRect(new SKRect(0, 440, Width, 652));
        Wanderer(canvas, WandererOf(slip), Middle, Fit(690, 698), Fit(184, 150), Hat, shadow: false);
        canvas.Restore();

        P(canvas, "M196 640H380L364 730Q288 744 212 730Z", Tone.Dots, 0, 0, 5);
        for (var i = 0; i < 3; i++)
            Line(canvas, Svg($"M{202 + i * 4} {664 + i * 22}Q288 {674 + i * 22} {374 - i * 4} {664 + i * 22}"), 3);
        for (var i = 1; i < 8; i++)
            Line(canvas, Svg($"M{196 + i * 23} 648L{212 + i * 19} 732"));

        P(canvas, "M188 628H388V648H188Z", Tone.Black, 0, 0, 4);
    }

    // The QR code in a frame, hung from the basket. Returns the frame's bottom edge.
    private static float Cargo(SKCanvas canvas, SlipDetails slip)
    {
        var frame = new SKRect(168, 792, 408, 1032);
        Line(canvas, "M222 736L176 792M354 736L400 792M288 740V792", 4);
        StrokeRect(canvas, frame, 6);
        StrokeRect(canvas, SKRect.Inflate(frame, -11, -11), 2);
        foreach (var x in new[] { frame.Left, frame.Right })
        {
            Dot(canvas, x, frame.Top, 9);
            Dot(canvas, x, frame.Bottom, 9);
        }

        Qr(canvas, slip.Url, Middle, 822, 180);
        return frame.Bottom;
    }
}
