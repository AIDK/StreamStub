using SkiaSharp;

namespace StreamStub.Worker.Printing;

// Small black-and-white New Year drawings shared by the New Year slip styles.
internal static class NewYearDraw
{
    // The year being welcomed: a stream that started late on 31 December still belongs to the new one.
    public static int Year(DateTimeOffset start) => start.Month == 12 ? start.Year + 1 : start.Year;

    private static SKPaint Ink(bool fill, float thickness = 0) => new()
    {
        Color = SKColors.Black,
        IsAntialias = true,
        Style = fill ? SKPaintStyle.Fill : SKPaintStyle.Stroke,
        StrokeWidth = thickness,
        StrokeCap = SKStrokeCap.Round,
        StrokeJoin = SKStrokeJoin.Round,
    };

    // A burst of rays, long and short in turn, each ending in a spark.
    public static void Firework(SKCanvas canvas, float cx, float cy, float radius, int rays = 16)
    {
        using var line = Ink(fill: false, 3);
        using var spark = Ink(fill: true);
        for (var i = 0; i < rays; i++)
        {
            var angle = i * 2 * MathF.PI / rays;
            var dx = MathF.Cos(angle);
            var dy = MathF.Sin(angle);
            var reach = i % 2 == 0 ? radius : radius * 0.68f;
            canvas.DrawLine(cx + dx * reach * 0.3f, cy + dy * reach * 0.3f, cx + dx * reach * 0.82f, cy + dy * reach * 0.82f, line);
            canvas.DrawCircle(cx + dx * reach, cy + dy * reach, i % 2 == 0 ? 4 : 3, spark);
        }

        canvas.DrawCircle(cx, cy, radius * 0.09f, spark);
    }

    // Two champagne flutes tipped towards each other, with bubbles rising between them. Returns the y below their feet.
    public static float Toast(SKCanvas canvas, float cx, float top)
    {
        const float height = 210;
        foreach (var side in new[] { -1, 1 })
        {
            canvas.Save();
            canvas.Translate(cx + side * 62, top + 35);
            canvas.RotateDegrees(-side * 16);
            Flute(canvas);
            canvas.Restore();
        }

        using var bubble = Ink(fill: false, 2.5f);
        foreach (var (dx, dy, r) in new[] { (0f, 52f, 6f), (-13f, 31f, 4f), (11f, 24f, 8f), (-4f, 6f, 5f), (24f, 3f, 4f), (-27f, 9f, 7f) })
            canvas.DrawCircle(cx + dx, top + dy, r, bubble);

        return top + height;
    }

    // One flute with the middle of its rim at (0, 0): an outlined bowl half full of black champagne, stem and foot.
    private static void Flute(SKCanvas canvas)
    {
        using var builder = new SKPathBuilder();
        builder.MoveTo(-30, 0);
        builder.QuadTo(-32, 80, 0, 100);
        builder.QuadTo(32, 80, 30, 0);
        using var bowl = builder.Detach();

        using var fill = Ink(fill: true);
        using var line = Ink(fill: false, 4);

        canvas.Save();
        canvas.ClipRect(new SKRect(-40, 34, 40, 110));
        canvas.DrawPath(bowl, fill);
        canvas.Restore();

        canvas.DrawPath(bowl, line);
        canvas.DrawLine(0, 100, 0, 158, line);
        canvas.DrawOval(0, 162, 28, 6, fill);
    }

    // A clock face with both hands almost at twelve. Returns the y below it.
    public static float Clock(SKCanvas canvas, float cx, float top, float radius)
    {
        var cy = top + radius;
        using var rim = Ink(fill: false, 7);
        using var inner = Ink(fill: false, 2);
        canvas.DrawCircle(cx, cy, radius - 4, rim);
        canvas.DrawCircle(cx, cy, radius - 14, inner);

        using var tick = Ink(fill: false, 3);
        using var hour = Ink(fill: false, 8);
        for (var i = 0; i < 12; i++)
        {
            var angle = i * MathF.PI / 6;
            var dx = MathF.Sin(angle);
            var dy = -MathF.Cos(angle);
            var from = radius - (i % 3 == 0 ? 36 : 28);
            canvas.DrawLine(cx + dx * from, cy + dy * from, cx + dx * (radius - 20), cy + dy * (radius - 20), i % 3 == 0 ? hour : tick);
        }

        // One minute to midnight.
        var minute = -MathF.PI / 30;
        canvas.DrawLine(cx, cy, cx + MathF.Sin(minute) * radius * 0.68f, cy - MathF.Cos(minute) * radius * 0.68f, tick);
        canvas.DrawLine(cx, cy, cx, cy - radius * 0.45f, hour);

        using var pin = Ink(fill: true);
        canvas.DrawCircle(cx, cy, 9, pin);

        return top + radius * 2;
    }

    // Scattered squares, dots, triangles and streamers inside the area. The seed keeps every print the same.
    public static void Confetti(SKCanvas canvas, SKRect area, int count, int seed)
    {
        const float cell = 34;
        var random = new Random(seed);
        var columns = Math.Max(1, (int)(area.Width / cell));
        var rows = Math.Max(1, (int)MathF.Ceiling((float)count / columns));
        var stepX = area.Width / columns;
        var stepY = area.Height / rows;

        using var fill = Ink(fill: true);
        using var line = Ink(fill: false, 3);

        for (var i = 0; i < count; i++)
        {
            // One piece per grid cell, jittered, so pieces spread out without piling up.
            var x = area.Left + (i % columns + 0.3f + 0.4f * random.NextSingle()) * stepX;
            var y = area.Top + (i / columns + 0.3f + 0.4f * random.NextSingle()) * stepY;

            canvas.Save();
            canvas.Translate(x, y);
            canvas.RotateDegrees(random.Next(360));

            switch (random.Next(4))
            {
                case 0:
                    canvas.DrawRect(-7, -4, 14, 8, fill);
                    break;
                case 1:
                    canvas.DrawCircle(0, 0, 4.5f, fill);
                    break;
                case 2:
                    using (var builder = new SKPathBuilder())
                    {
                        builder.MoveTo(0, -8);
                        builder.LineTo(7, 5);
                        builder.LineTo(-7, 5);
                        builder.Close();
                        using var triangle = builder.Detach();
                        canvas.DrawPath(triangle, line);
                    }

                    break;
                default:
                    using (var builder = new SKPathBuilder())
                    {
                        builder.MoveTo(-12, 0);
                        builder.QuadTo(-6, -9, 0, 0);
                        builder.QuadTo(6, 9, 12, 0);
                        using var streamer = builder.Detach();
                        canvas.DrawPath(streamer, line);
                    }

                    break;
            }

            canvas.Restore();
        }
    }
}
