using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A three-panel comic strip: a notification pings, the streamer goes live in a burst and a speech bubble, and a caption hands over the QR code.
public sealed class ComicStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin;
    private const float Right = Width - Margin;
    private const float Pad = 20;
    private const float Gutter = 14;
    private const float PanelStroke = 6;
    private const int QrSize = 170;

    public override string Name => "comic";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heavy = fonts.Get("Comic Sans MS", SKFontStyle.Bold);

        var y = Margin + 3f;
        y = PanelOne(canvas, heavy, y) + Gutter;
        y = PanelTwo(canvas, fonts, heavy, slip, y) + Gutter;
        y = PanelThree(canvas, heavy, slip, y);
        return y + 3 + BottomPadding;
    }

    // Panel 1: halftone sky, the caption, a monitor and a "PING!" sound effect.
    private static float PanelOne(SKCanvas canvas, SKTypeface heavy, float top)
    {
        const float height = 210;
        var panel = new SKRect(Left, top, Right, top + height);
        Halftone(canvas, panel, 16);

        var caption = "MEANWHILE, ON TWITCH...";
        var captionWidth = MeasureText(heavy, 20, caption) + 24;
        var captionBox = new SKRect(panel.Left + 14, panel.Top + 14, panel.Left + 14 + captionWidth, panel.Top + 14 + 38);
        FilledRect(canvas, captionBox);
        StrokeRect(canvas, captionBox, 3);
        Text(canvas, caption, heavy, 20, captionBox.Left + 12, captionBox.Top + 7, SKTextAlign.Left);

        // PING! tilted up, on a white patch so the dots do not fight the letters.
        canvas.Save();
        canvas.RotateDegrees(-12, panel.Left + 130, panel.Top + 140);
        var pingBox = new SKRect(panel.Left + 40, panel.Top + 104, panel.Left + 230, panel.Top + 176);
        FilledRect(canvas, pingBox);
        Text(canvas, "PING!", heavy, 52, pingBox.MidX, pingBox.Top + 4, SKTextAlign.Center, pingBox.Width - 10);
        canvas.Restore();

        Monitor(canvas, new SKRect(panel.Right - 190, panel.Top + 52, panel.Right - 30, panel.Top + 150), heavy);

        StrokeRect(canvas, panel, PanelStroke);
        return panel.Bottom;
    }

    // Panel 2: the burst with LIVE! knocked out, and a speech bubble carrying the name and game.
    private static float PanelTwo(SKCanvas canvas, SlipFonts fonts, SKTypeface heavy, SlipDetails slip, float top)
    {
        var left = Left + Pad;
        var right = Right - Pad;
        var contentWidth = right - left;
        var centre = Width / 2f;

        const float radius = 92;
        var burstCentreY = top + 20 + radius;
        using (var burst = Burst(centre, burstCentreY, radius, radius * 0.72f, 14))
        {
            using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
            canvas.DrawPath(burst, paint);
        }

        using (var liveFont = new SKFont(heavy, 60))
        {
            var metrics = liveFont.Metrics;
            var liveTop = burstCentreY - (metrics.Descent - metrics.Ascent) / 2;
            Text(canvas, "LIVE!", heavy, 60, centre, liveTop, SKTextAlign.Center, radius * 1.3f, inverse: true);
        }

        // The tail points up at the burst, so the bubble starts well below it.
        var bubbleTop = burstCentreY + radius + 40;
        var inner = contentWidth - 40;
        var textBottom = Fitted(canvas, fonts.For(heavy, slip.Name), slip.Name, bubbleTop + 18, centre, SKTextAlign.Center, inner, 44, 22, 2);
        textBottom = Text(canvas, "is live now!", heavy, 28, centre, textBottom + 2, SKTextAlign.Center, inner);
        if (slip.HasGame)
        {
            var game = $"Playing {slip.Game}";
            textBottom = Fitted(canvas, fonts.For(heavy, game), game, textBottom + 6, centre, SKTextAlign.Center, inner, 22, 16, 2);
        }

        var bubbleBottom = textBottom + 18;
        DrawBubble(canvas, new SKRect(left, bubbleTop, right, bubbleBottom), centre);

        var panel = new SKRect(Left, top, Right, bubbleBottom + 22);
        StrokeRect(canvas, panel, PanelStroke);
        return panel.Bottom;
    }

    // Panel 3: the QR code in a "next" box, a call to action and a to-be-continued caption.
    private static float PanelThree(SKCanvas canvas, SKTypeface heavy, SlipDetails slip, float top)
    {
        var left = Left + Pad;
        var right = Right - Pad;

        var qrTop = top + 22;
        var qrBottom = Qr(canvas, slip.Url, left + QrSize / 2f, qrTop, QrSize);
        StrokeRect(canvas, new SKRect(left - 10, qrTop - 10, left + QrSize + 10, qrBottom + 10), 3);

        var textLeft = left + QrSize + 36;
        var textWidth = right - textLeft;
        var ty = qrTop - 2;
        ty = Text(canvas, "SCAN TO", heavy, 34, textLeft, ty, SKTextAlign.Left, textWidth);
        ty = Text(canvas, "WATCH!", heavy, 34, textLeft, ty, SKTextAlign.Left, textWidth) + 10;
        ty = Text(canvas, slip.ShortDate, heavy, 18, textLeft, ty, SKTextAlign.Left, textWidth) + 2;
        Text(canvas, $"at {slip.Time}", heavy, 18, textLeft, ty, SKTextAlign.Left, textWidth);

        var caption = "TO BE CONTINUED...";
        var captionWidth = MeasureText(heavy, 20, caption) + 24;
        var captionTop = qrBottom + 26;
        var captionBox = new SKRect(right - captionWidth, captionTop, right, captionTop + 38);
        FilledRect(canvas, captionBox);
        StrokeRect(canvas, captionBox, 3);
        Text(canvas, caption, heavy, 20, captionBox.Left + 12, captionBox.Top + 7, SKTextAlign.Left);

        var panel = new SKRect(Left, top, Right, captionBox.Bottom + 18);
        StrokeRect(canvas, panel, PanelStroke);
        return panel.Bottom;
    }

    // A little monitor showing a play button, with sound-wave ticks at its corners.
    private static void Monitor(SKCanvas canvas, SKRect body, SKTypeface heavy)
    {
        FilledRect(canvas, body);
        using var builder = new SKPathBuilder();
        builder.AddRoundRect(body, 10, 10);
        using var outline = builder.Detach();
        Stroke(canvas, outline, 5);

        var screen = SKRect.Inflate(body, -12, -12);
        StrokeRect(canvas, screen, 2);

        using var play = new SKPathBuilder();
        play.MoveTo(screen.MidX - 12, screen.MidY - 16);
        play.LineTo(screen.MidX + 18, screen.MidY);
        play.LineTo(screen.MidX - 12, screen.MidY + 16);
        play.Close();
        using var triangle = play.Detach();
        using var fill = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
        canvas.DrawPath(triangle, fill);

        Text(canvas, "LIVE", heavy, 14, screen.Left + 8, screen.Top + 4, SKTextAlign.Left);

        // Stand.
        Fill(canvas, body.MidX - 5, body.Bottom + 2, 10, 14);
        Fill(canvas, body.MidX - 30, body.Bottom + 16, 60, 6);

        // Sound ticks.
        using var tick = new SKPaint { Color = SKColors.Black, IsAntialias = true, StrokeWidth = 4, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
        canvas.DrawLine(body.Left - 10, body.Top - 4, body.Left - 24, body.Top - 16, tick);
        canvas.DrawLine(body.Left - 14, body.Top + 14, body.Left - 32, body.Top + 12, tick);
        canvas.DrawLine(body.Right + 10, body.Top - 4, body.Right + 24, body.Top - 16, tick);
    }

    private static void FilledRect(SKCanvas canvas, SKRect rect)
    {
        using var paint = new SKPaint { Color = SKColors.White, IsAntialias = false, Style = SKPaintStyle.Fill };
        canvas.DrawRect(rect, paint);
    }

    // An even field of small dots, the classic comic shading.
    private static void Halftone(SKCanvas canvas, SKRect area, float step)
    {
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
        var row = 0;
        for (var y = area.Top + step / 2; y < area.Bottom; y += step * 0.75f, row++)
        {
            for (var x = area.Left + (row % 2 == 0 ? step / 2 : step); x < area.Right; x += step)
            {
                // Dots swell towards the bottom of the panel.
                var radius = 1.2f + 2.8f * (y - area.Top) / area.Height;
                canvas.DrawCircle(x, y, radius, paint);
            }
        }
    }

    // A spiky star: alternating outer and inner radius.
    private static SKPath Burst(float cx, float cy, float outer, float inner, int spikes)
    {
        using var builder = new SKPathBuilder();
        for (var i = 0; i < spikes * 2; i++)
        {
            var radius = i % 2 == 0 ? outer : inner;
            var angle = Math.PI * i / spikes - Math.PI / 2;
            var point = new SKPoint(cx + (float)(radius * Math.Cos(angle)), cy + (float)(radius * Math.Sin(angle)));
            if (i == 0)
                builder.MoveTo(point);
            else
                builder.LineTo(point);
        }

        builder.Close();
        return builder.Detach();
    }

    // A round-cornered bubble outline with a tail on top. The text is already drawn inside it.
    private static void DrawBubble(SKCanvas canvas, SKRect box, float tailX)
    {
        using var shape = new SKPathBuilder();
        shape.AddRoundRect(box, 28, 28);
        using var body = shape.Detach();
        using var tailBuilder = new SKPathBuilder();
        tailBuilder.MoveTo(tailX - 22, box.Top + 4);
        tailBuilder.LineTo(tailX, box.Top - 24);
        tailBuilder.LineTo(tailX + 22, box.Top + 4);
        tailBuilder.Close();
        using var tail = tailBuilder.Detach();
        using var outline = body.Op(tail, SKPathOp.Union) ?? body;
        Stroke(canvas, outline, 4);

        // Hide the stroke line where the tail joins the bubble.
        FilledRect(canvas, new SKRect(tailX - 19, box.Top - 1, tailX + 19, box.Top + 5));
    }
}
