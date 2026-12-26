using SkiaSharp;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// A postcard: a greeting on top, a handwritten-style message on the left, and a stamp (the QR code) with a postmark below it on the right.
public sealed class PostcardStyle(TimeZoneInfo? timeZone = null) : SlipStyle(timeZone)
{
    private const int Width = SlipRenderer.Width;
    private const float Left = Margin;
    private const float Right = Width - Margin;
    private const float Pad = 20;
    private const int QrSize = 150;
    private const float StampPad = 12;

    public override string Name => "postcard";

    internal override float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip)
    {
        var heading = fonts.Get("Georgia", SKFontStyle.BoldItalic);
        var italic = fonts.Get("Georgia", SKFontStyle.Italic);
        var body = fonts.Get("Georgia");
        var label = fonts.Get("Segoe UI", SKFontStyle.Bold);

        var left = Left + Pad;
        var right = Right - Pad;
        var contentWidth = right - left;
        var top = Margin + 4f;

        var sceneBottom = Scene(canvas, new SKRect(left, top + 18, right, top + 150));
        var y = sceneBottom + 14;
        y = Text(canvas, "Greetings from", italic, 26, Width / 2f, y, SKTextAlign.Center, contentWidth) + 0;
        y = Text(canvas, "TWITCH!", heading, 60, Width / 2f, y, SKTextAlign.Center, contentWidth) + 10;
        Fill(canvas, left, y, contentWidth, 3);
        y += 22;

        // Message column on the left, divided from the stamp column by a vertical line.
        var stampSize = QrSize + 2 * StampPad;
        var stampLeft = right - stampSize;
        var columnTop = y;
        var messageWidth = stampLeft - 28 - left;

        var my = columnTop;
        my = Text(canvas, "Dear friend,", italic, 26, left, my, SKTextAlign.Left, messageWidth) + 6;
        var intro = $"{slip.Name} has just gone live";
        my = Paragraph(canvas, intro, fonts.For(body, intro), 24, left, my, messageWidth, 4, gap: 2);
        if (slip.HasGame)
        {
            var game = $"playing {slip.Game}.";
            my = Paragraph(canvas, game, fonts.For(body, game), 24, left, my, messageWidth, 3, gap: 2);
        }

        my = Text(canvas, "Wish you were here!", italic, 26, left, my + 8, SKTextAlign.Left, messageWidth) + 8;
        var sign = $"Love, {slip.Name}";
        my = Text(canvas, sign, fonts.For(italic, sign), 22, left, my + 4, SKTextAlign.Left, messageWidth) + 8;

        // The stamp: a framed QR code with a dashed inner frame.
        var stampBox = new SKRect(stampLeft, columnTop, right, columnTop + stampSize);
        DrawStamp(canvas, stampBox);
        Qr(canvas, slip.Url, stampBox.MidX, stampBox.Top + StampPad, QrSize);
        const float postmarkRadius = 46;
        var postmarkY = stampBox.Bottom + 12 + postmarkRadius;
        DrawPostmark(canvas, stampBox.MidX, postmarkY, postmarkRadius, label, slip.ShortDate, slip.Time);

        var columnBottom = Math.Max(my, postmarkY + postmarkRadius + 8);
        Fill(canvas, stampLeft - 14, columnTop, 2, columnBottom - columnTop);
        y = columnBottom + 14;

        // Address lines: the first is the stream link, the others stay empty for charm.
        var link = $"To: {slip.ShortUrl}";
        y = Text(canvas, link, fonts.For(italic, link), 24, left, y, SKTextAlign.Left, contentWidth) + 4;
        Fill(canvas, left, y, contentWidth, 2);
        y += 22;
        Fill(canvas, left, y, contentWidth, 2);
        y += 22;
        Fill(canvas, left, y, contentWidth, 2);

        var bottom = y + 22;
        StrokeRect(canvas, new SKRect(Left, top, Right, bottom), 4);
        return bottom + 2 + BottomPadding;
    }

    // A little landscape: sun with rays, two mountains with snow caps, pine trees and waves. Black and white only.
    private static float Scene(SKCanvas canvas, SKRect box)
    {
        canvas.Save();
        canvas.ClipRect(box);

        using var line = new SKPaint { Color = SKColors.Black, IsAntialias = true, StrokeWidth = 3, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
        using var solid = new SKPaint { Color = SKColors.Black, IsAntialias = true, Style = SKPaintStyle.Fill };
        using var white = new SKPaint { Color = SKColors.White, IsAntialias = true, Style = SKPaintStyle.Fill };

        // Sun, top right, with rays.
        var sun = new SKPoint(box.Right - 80, box.Top + 42);
        canvas.DrawCircle(sun, 20, solid);
        for (var i = 0; i < 12; i++)
        {
            var angle = Math.PI * 2 * i / 12;
            canvas.DrawLine(sun.X + (float)(28 * Math.Cos(angle)), sun.Y + (float)(28 * Math.Sin(angle)),
                sun.X + (float)(38 * Math.Cos(angle)), sun.Y + (float)(38 * Math.Sin(angle)), line);
        }

        // Mountains, with white caps.
        var baseY = box.Bottom - 30;
        Triangle(canvas, solid, box.Left + 30, baseY, box.Left + 150, box.Top + 22, box.Left + 270, baseY);
        Triangle(canvas, solid, box.Left + 200, baseY, box.Left + 310, box.Top + 48, box.Left + 420, baseY);
        Triangle(canvas, white, box.Left + 150 - 26, box.Top + 22 + 40, box.Left + 150, box.Top + 22, box.Left + 150 + 26, box.Top + 22 + 40);
        Triangle(canvas, white, box.Left + 310 - 20, box.Top + 48 + 32, box.Left + 310, box.Top + 48, box.Left + 310 + 20, box.Top + 48 + 32);

        // Pine trees along the front.
        foreach (var x in new[] { box.Left + 36f, box.Left + 62f, box.Right - 70f, box.Right - 44f })
        {
            Triangle(canvas, solid, x - 14, baseY + 2, x, baseY - 40, x + 14, baseY + 2);
            canvas.DrawRect(x - 2, baseY + 2, 4, 8, solid);
        }

        // Waves.
        for (var row = 0; row < 2; row++)
        {
            using var wave = new SKPathBuilder();
            var wy = baseY + 12 + row * 9;
            wave.MoveTo(box.Left, wy);
            for (var x = box.Left; x < box.Right; x += 20)
            {
                wave.QuadTo(x + 5, wy - 5, x + 10, wy);
                wave.QuadTo(x + 15, wy + 5, x + 20, wy);
            }

            using var path = wave.Detach();
            canvas.DrawPath(path, line);
        }

        canvas.Restore();
        StrokeRect(canvas, box, 3);
        return box.Bottom;
    }

    private static void Triangle(SKCanvas canvas, SKPaint paint, float x1, float y1, float x2, float y2, float x3, float y3)
    {
        using var builder = new SKPathBuilder();
        builder.MoveTo(x1, y1);
        builder.LineTo(x2, y2);
        builder.LineTo(x3, y3);
        builder.Close();
        using var path = builder.Detach();
        canvas.DrawPath(path, paint);
    }

    // A square with a dashed inner frame, a rough stand-in for a perforated stamp edge.
    private static void DrawStamp(SKCanvas canvas, SKRect box)
    {
        StrokeRect(canvas, box, 3);
        using var effect = SKPathEffect.CreateDash([6, 5], 0);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = false, StrokeWidth = 2, Style = SKPaintStyle.Stroke, PathEffect = effect };
        var inner = SKRect.Inflate(box, -5, -5);
        canvas.DrawRect(inner, paint);
    }

    // A circular date stamp under the stamp.
    private static void DrawPostmark(SKCanvas canvas, float cx, float cy, float radius, SKTypeface face, string date, string time)
    {
        using var builder = new SKPathBuilder();
        builder.AddCircle(cx, cy, radius);
        builder.AddCircle(cx, cy, radius - 6);
        using var rings = builder.Detach();
        Stroke(canvas, rings, 2);

        var day = date.Split(' ');
        var line1 = day.Length >= 3 ? $"{day[1]} {day[2].ToUpperInvariant()}" : date;
        var y = cy - 22;
        y = Text(canvas, "TWITCH", face, 14, cx, y, SKTextAlign.Center) + 0;
        y = Text(canvas, line1, face, 16, cx, y, SKTextAlign.Center) + 0;
        Text(canvas, time, face, 16, cx, y, SKTextAlign.Center);
    }
}
