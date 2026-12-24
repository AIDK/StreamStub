using SkiaSharp;

namespace StreamStub.Worker.Printing;

// Small black-and-white Christmas drawings shared by the seasonal slip styles.
internal static class ChristmasDraw
{
    private static SKPaint Ink(bool fill, float thickness = 0) => new()
    {
        Color = SKColors.Black,
        IsAntialias = true,
        Style = fill ? SKPaintStyle.Fill : SKPaintStyle.Stroke,
        StrokeWidth = thickness,
        StrokeCap = SKStrokeCap.Round,
        StrokeJoin = SKStrokeJoin.Round,
    };

    // A solid five-pointed star.
    public static void Star(SKCanvas canvas, float cx, float cy, float outer, float inner)
    {
        using var builder = new SKPathBuilder();
        for (var i = 0; i < 10; i++)
        {
            var radius = i % 2 == 0 ? outer : inner;
            var angle = -MathF.PI / 2 + i * MathF.PI / 5;
            var x = cx + radius * MathF.Cos(angle);
            var y = cy + radius * MathF.Sin(angle);
            if (i == 0)
                builder.MoveTo(x, y);
            else
                builder.LineTo(x, y);
        }

        builder.Close();
        using var path = builder.Detach();
        using var paint = Ink(fill: true);
        canvas.DrawPath(path, paint);
    }

    // Six arms with a small V near the tip of each.
    public static void Snowflake(SKCanvas canvas, float cx, float cy, float radius)
    {
        using var paint = Ink(fill: false, 2.5f);
        for (var i = 0; i < 6; i++)
        {
            var angle = i * MathF.PI / 3;
            var dx = MathF.Cos(angle);
            var dy = MathF.Sin(angle);
            canvas.DrawLine(cx, cy, cx + dx * radius, cy + dy * radius, paint);

            var bx = cx + dx * radius * 0.6f;
            var by = cy + dy * radius * 0.6f;
            foreach (var side in new[] { -1, 1 })
            {
                var branch = angle + side * MathF.PI / 4;
                canvas.DrawLine(bx, by, bx + MathF.Cos(branch) * radius * 0.35f, by + MathF.Sin(branch) * radius * 0.35f, paint);
            }
        }
    }

    // A row of snowflakes spread evenly between two x positions. Returns the y below the row.
    public static float SnowRow(SKCanvas canvas, float top, float left, float right, int count, float radius)
    {
        var step = (right - left) / (count - 1);
        for (var i = 0; i < count; i++)
            Snowflake(canvas, left + i * step, top + radius, i % 2 == 0 ? radius : radius * 0.7f);

        return top + radius * 2;
    }

    // Four pointed leaves fanning out from three berries.
    public static void Holly(SKCanvas canvas, float cx, float cy, float size)
    {
        using var ink = Ink(fill: true);
        using var white = new SKPaint { Color = SKColors.White, IsAntialias = true };
        using var vein = new SKPaint { Color = SKColors.White, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f };

        var length = size * 0.85f;
        var half = size * 0.2f;
        foreach (var angle in new[] { -28f, 28f, 152f, 208f })
        {
            canvas.Save();
            canvas.Translate(cx, cy);
            canvas.RotateDegrees(angle);
            using var builder = new SKPathBuilder();
            builder.MoveTo(0, 0);
            builder.QuadTo(length * 0.5f, -half * 2, length, 0);
            builder.QuadTo(length * 0.5f, half * 2, 0, 0);
            builder.Close();
            using var leaf = builder.Detach();
            canvas.DrawPath(leaf, ink);
            canvas.DrawLine(length * 0.1f, 0, length * 0.85f, 0, vein);
            canvas.Restore();
        }

        // Berries sit on top, each ringed in white so they stay separate from the leaves.
        var radius = size * 0.15f;
        foreach (var (dx, dy) in new[] { (0f, -0.12f), (-0.14f, 0.1f), (0.14f, 0.1f) })
        {
            var x = cx + dx * size;
            var y = cy + dy * size;
            canvas.DrawCircle(x, y, radius + 2.5f, white);
            canvas.DrawCircle(x, y, radius, ink);
            canvas.DrawCircle(x - radius * 0.3f, y - radius * 0.3f, radius * 0.22f, white);
        }
    }

    // A tree of three stacked tiers with a star and baubles. Returns the y below the trunk.
    public static float Tree(SKCanvas canvas, float cx, float top)
    {
        const float tierHeight = 90;
        const float step = 65;
        float[] halfWidths = [70, 100, 130];
        var apex0 = top + 34;

        using var fill = Ink(fill: true);
        using var gap = new SKPaint { Color = SKColors.White, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5, StrokeJoin = SKStrokeJoin.Round };
        using var bauble = new SKPaint { Color = SKColors.White, IsAntialias = true };
        using var rim = Ink(fill: false, 2);

        for (var i = 0; i < halfWidths.Length; i++)
        {
            var apex = apex0 + i * step;
            using var builder = new SKPathBuilder();
            builder.MoveTo(cx, apex);
            builder.LineTo(cx + halfWidths[i], apex + tierHeight);
            builder.LineTo(cx - halfWidths[i], apex + tierHeight);
            builder.Close();
            using var tier = builder.Detach();
            canvas.DrawPath(tier, fill);
            canvas.DrawPath(tier, gap);

            // White baubles with a thin rim, near the bottom of each tier.
            var y = apex + tierHeight * 0.68f;
            var reach = halfWidths[i] * 0.68f * 0.55f;
            foreach (var x in new[] { cx - reach, cx + reach })
            {
                canvas.DrawCircle(x, y, 8, bauble);
                canvas.DrawCircle(x, y, 8, rim);
            }
        }

        var trunkTop = apex0 + (halfWidths.Length - 1) * step + tierHeight;
        canvas.DrawRect(cx - 18, trunkTop, 36, 28, fill);
        Star(canvas, cx, apex0 - 6, 30, 13);

        return trunkTop + 28;
    }

    // A bow: two loops, a knot and a short string hanging down from it. Returns the y where the string ends.
    public static float Bow(SKCanvas canvas, float cx, float cy, float stringLength)
    {
        using var loop = Ink(fill: false, 4);
        foreach (var side in new[] { -1, 1 })
        {
            canvas.Save();
            canvas.Translate(cx + side * 46, cy);
            canvas.RotateDegrees(side * -18);
            canvas.DrawOval(0, 0, 44, 22, loop);
            canvas.Restore();
        }

        using var knot = Ink(fill: true);
        canvas.DrawCircle(cx, cy, 10, knot);

        using var line = Ink(fill: false, 3);
        canvas.DrawLine(cx, cy + 10, cx, cy + 10 + stringLength, line);
        return cy + 10 + stringLength;
    }

    // A punched hole: a white disc with a black rim.
    public static void Hole(SKCanvas canvas, float cx, float cy, float radius)
    {
        using var white = new SKPaint { Color = SKColors.White, IsAntialias = true };
        canvas.DrawCircle(cx, cy, radius, white);
        using var rim = Ink(fill: false, 3);
        canvas.DrawCircle(cx, cy, radius, rim);
    }
}
