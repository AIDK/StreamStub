using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// An old CRT television: rabbit-ear antenna, a rounded screen with the broadcast on it, knobs and a speaker grille on the side, and little legs.
public sealed class RetroTvStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float CabinetLeft = Margin;
    private const float CabinetRight = Width - Margin;
    private const float ScreenLeft = CabinetLeft + 24;
    private const float ScreenRight = ScreenLeft + 350;
    private const float PanelLeft = ScreenRight + 22;
    private const float PanelRight = CabinetRight - 22;
    private const float ScreenPad = 24;
    private const int QrSize = 160;
    private const float AntennaHeight = 90;

    public override string Name => "retrotv";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.Bold);
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);
        var body = fonts.Get("Georgia");

        var cabinetTop = Margin + AntennaHeight;
        Antenna(canvas, Width / 2f, cabinetTop);

        var screenTop = cabinetTop + 24;
        var textLeft = ScreenLeft + ScreenPad;
        var textRight = ScreenRight - ScreenPad;
        var textWidth = textRight - textLeft;
        var centre = (ScreenLeft + ScreenRight) / 2f;

        // Everything on the screen is drawn first; the screen frame is sized to fit it afterwards.
        var y = screenTop + 30;
        Text(canvas, "CH 3", label, 18, textRight, y, SKTextAlign.Right);
        y = Text(canvas, "NOW BROADCASTING", label, 18, centre, y + 22, SKTextAlign.Center, textWidth) + 10;

        y = Fitted(canvas, fonts.For(heading, slip.Name), slip.Name, y, centre, SKTextAlign.Center, textWidth, 46, 22, 2) + 2;
        y = Text(canvas, "IS LIVE!", heading, 34, centre, y, SKTextAlign.Center, textWidth) + 10;

        if (slip.HasGame)
            y = Fitted(canvas, fonts.For(body, slip.Game), slip.Game, y, centre, SKTextAlign.Center, textWidth, 24, 16, 2) + 12;

        y = Qr(canvas, slip.Url, centre, y + 4, QrSize) + 14;
        y = Text(canvas, $"{slip.ShortDate}  {slip.Time}", label, 18, centre, y, SKTextAlign.Center, textWidth) + 4;
        y = Text(canvas, "STAY TUNED", label, 18, centre, y, SKTextAlign.Center, textWidth);

        var screenBottom = y + 26;
        var screen = new SKRect(ScreenLeft, screenTop, ScreenRight, screenBottom);
        using (var bezel = new SKPathBuilder())
        {
            bezel.AddRoundRect(screen, 44, 44);
            using var path = bezel.Detach();
            Stroke(canvas, path, 8);
        }

        // Control panel: two dials and a speaker grille.
        var panelWidth = PanelRight - PanelLeft;
        var panelCentre = (PanelLeft + PanelRight) / 2f;
        var knobRadius = Math.Min(30, panelWidth / 2 - 4);
        var knobY = screenTop + 44;
        Knob(canvas, panelCentre, knobY, knobRadius, 35);
        Text(canvas, "CH", label, 16, panelCentre, knobY + knobRadius + 6, SKTextAlign.Center);
        knobY += 2 * knobRadius + 52;
        Knob(canvas, panelCentre, knobY, knobRadius, -50);
        var grilleTop = Text(canvas, "VOL", label, 16, panelCentre, knobY + knobRadius + 6, SKTextAlign.Center) + 22;
        for (var gy = grilleTop; gy < screenBottom - 12; gy += 12)
            Fill(canvas, PanelLeft + 6, gy, panelWidth - 12, 4);

        // Cabinet around the lot, with two short legs.
        var cabinetBottom = screenBottom + 24;
        using (var outline = new SKPathBuilder())
        {
            outline.AddRoundRect(new SKRect(CabinetLeft, cabinetTop, CabinetRight, cabinetBottom), 34, 34);
            using var path = outline.Detach();
            Stroke(canvas, path, 6);
        }

        Leg(canvas, CabinetLeft + 60, cabinetBottom);
        Leg(canvas, CabinetRight - 60, cabinetBottom);

        return cabinetBottom + 26 + BottomPadding;
    }

    // Two rabbit ears from a small base dome on top of the set.
    private static void Antenna(SKCanvas canvas, float x, float cabinetTop)
    {
        using var rod = new SKPaint { Color = SKColors.Black, IsAntialias = true, StrokeWidth = 5, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
        using var tip = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
        var baseY = cabinetTop - 6;
        canvas.DrawLine(x, baseY, x - 90, baseY - 66, rod);
        canvas.DrawLine(x, baseY, x + 90, baseY - 66, rod);
        canvas.DrawCircle(x - 90, baseY - 66, 6, tip);
        canvas.DrawCircle(x + 90, baseY - 66, 6, tip);
        canvas.DrawCircle(x, baseY, 12, tip);
    }

    // A dial with a pointer at the given angle (degrees from straight up).
    private static void Knob(SKCanvas canvas, float cx, float cy, float radius, float degrees)
    {
        using var ring = new SKPathBuilder();
        ring.AddCircle(cx, cy, radius);
        using var path = ring.Detach();
        Stroke(canvas, path, 4);

        using var line = new SKPaint { Color = SKColors.Black, IsAntialias = true, StrokeWidth = 4, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
        var angle = (degrees - 90) * Math.PI / 180;
        canvas.DrawLine(cx, cy, cx + (float)(radius * 0.8 * Math.Cos(angle)), cy + (float)(radius * 0.8 * Math.Sin(angle)), line);

        // Tick marks around the dial.
        for (var tick = -120; tick <= 120; tick += 60)
        {
            var a = (tick - 90) * Math.PI / 180;
            canvas.DrawLine(cx + (float)((radius + 5) * Math.Cos(a)), cy + (float)((radius + 5) * Math.Sin(a)),
                cx + (float)((radius + 10) * Math.Cos(a)), cy + (float)((radius + 10) * Math.Sin(a)), line);
        }
    }

    private static void Leg(SKCanvas canvas, float x, float cabinetBottom)
    {
        using var builder = new SKPathBuilder();
        builder.MoveTo(x - 14, cabinetBottom + 2);
        builder.LineTo(x + 14, cabinetBottom + 2);
        builder.LineTo(x + 20, cabinetBottom + 24);
        builder.LineTo(x - 20, cabinetBottom + 24);
        builder.Close();
        using var path = builder.Detach();
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
        canvas.DrawPath(path, paint);
    }
}
