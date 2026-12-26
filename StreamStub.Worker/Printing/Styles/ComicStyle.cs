using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A comic panel: halftone strip, a "LIVE!" burst, a speech bubble with the name and a caption box with the QR code.
public sealed class ComicStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin;
    private const float Right = Width - Margin;
    private const float Pad = 22;
    private const int QrSize = 170;

    public override string Name => "comic";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heavy = fonts.Get("Comic Sans MS", SKFontStyle.Bold);
        var left = Left + Pad;
        var right = Right - Pad;
        var contentWidth = right - left;
        var centre = Width / 2f;

        var top = Margin + 4f;
        Halftone(canvas, Left + 4, top + 4, Right - 4, top + 64);
        var y = top + 82;

        // Caption box in the corner, as in the first panel of a story.
        var caption = "MEANWHILE, ON TWITCH...";
        var captionWidth = MeasureText(heavy, 20, caption) + 24;
        FilledRect(canvas, left, y, captionWidth, 36);
        StrokeRect(canvas, new SKRect(left, y, left + captionWidth, y + 36), 3);
        Text(canvas, caption, heavy, 20, left + 12, y + 6, SKTextAlign.Left);
        y += 36 + 26;

        // The burst, with LIVE! knocked out in white.
        var burstRadius = 100f;
        var burstCentreY = y + burstRadius;
        using (var burst = Burst(centre, burstCentreY, burstRadius, burstRadius * 0.72f, 14))
        {
            using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
            canvas.DrawPath(burst, paint);
        }

        using (var liveFont = new SKFont(heavy, 64))
        {
            var metrics = liveFont.Metrics;
            var liveTop = burstCentreY - (metrics.Descent - metrics.Ascent) / 2;
            Text(canvas, "LIVE!", heavy, 64, centre, liveTop, SKTextAlign.Center, burstRadius * 1.3f, inverse: true);
        }

        y = burstCentreY + burstRadius + 44;

        // Speech bubble with a tail pointing up at the burst.
        var bubbleTop = y;
        var name = slip.Name;
        var bubbleInner = contentWidth - 40;
        var nameFace = fonts.For(heavy, name);
        var textTop = bubbleTop + 18;
        var textBottom = Fitted(canvas, nameFace, name, textTop, centre, SKTextAlign.Center, bubbleInner, 44, 22, 2);
        textBottom = Text(canvas, "is live now!", heavy, 28, centre, textBottom + 2, SKTextAlign.Center, bubbleInner);
        if (slip.HasGame)
        {
            var game = $"Playing {slip.Game}";
            textBottom = Fitted(canvas, fonts.For(heavy, game), game, textBottom + 6, centre, SKTextAlign.Center, bubbleInner, 22, 16, 2);
        }

        var bubbleBottom = textBottom + 18;
        DrawBubble(canvas, new SKRect(left, bubbleTop, right, bubbleBottom), centre);
        y = bubbleBottom + 28;

        // Caption box with the QR code and the date.
        var captionTop = y;
        var qrBottom = Qr(canvas, slip.Url, left + 12 + QrSize / 2f, captionTop + 14, QrSize);
        var textLeft = left + 12 + QrSize + 22;
        var textWidth = right - 12 - textLeft;
        var ty = captionTop + 20;
        ty = Text(canvas, "SCAN TO", heavy, 30, textLeft, ty, SKTextAlign.Left, textWidth);
        ty = Text(canvas, "WATCH!", heavy, 30, textLeft, ty, SKTextAlign.Left, textWidth) + 12;
        ty = Text(canvas, slip.ShortDate, heavy, 18, textLeft, ty, SKTextAlign.Left, textWidth) + 2;
        Text(canvas, slip.Time, heavy, 18, textLeft, ty, SKTextAlign.Left, textWidth);

        var boxBottom = qrBottom + 14;
        StrokeRect(canvas, new SKRect(left, captionTop, right, boxBottom), 4);

        var bottom = boxBottom + 22;
        StrokeRect(canvas, new SKRect(Left, top, Right, bottom), 8);
        return bottom + 4 + BottomPadding;
    }

    private static void FilledRect(SKCanvas canvas, float x, float y, float width, float height)
    {
        using var paint = new SKPaint { Color = SKColors.White, IsAntialias = false, Style = SKPaintStyle.Fill };
        canvas.DrawRect(x, y, width, height, paint);
    }

    // Dots that grow from left to right, the classic comic shading.
    private static void Halftone(SKCanvas canvas, float left, float top, float right, float bottom)
    {
        const float step = 14;
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
        var row = 0;
        for (var y = top + step / 2; y < bottom; y += step * 0.75f, row++)
        {
            for (var x = left + (row % 2 == 0 ? step / 2 : step); x < right; x += step)
            {
                var radius = 0.8f + 5.2f * (x - left) / (right - left);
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
        FilledRect(canvas, tailX - 19, box.Top - 1, 38, 6);
    }
}
