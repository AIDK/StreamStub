using SkiaSharp;

namespace StreamStub.Worker.Printing;

// Greys for a printer that only has black: dot and line patterns, from paper to solid ink.
internal enum Tone
{
    White,
    Dots,
    Hatch,
    Dense,
    Black,

    // Overlays: drawn over a tone, they only add ink.
    Shade,
    Lines
}

// Painting helpers for the Aloft slips: inked shapes with a shaded side, floating ground and clouds.
internal static class AloftDraw
{
    private static readonly Dictionary<Tone, SKBitmap> Patterns = new()
    {
        [Tone.Dots] = Pattern("##......", "##......", "........", "........", "....##..", "....##..", "........", "........"),
        [Tone.Hatch] = Pattern("##....", "#....#", "....##", "...##.", "..##..", ".##..."),
        [Tone.Dense] = Pattern("###.###.", "##...#..", "###.###.", "########", "#.###.##", "...###.#", "#.###.##", "########"),
        [Tone.Shade] = Pattern("##...", "#...#", "...##", "..##.", ".##.."),
        [Tone.Lines] = Pattern("#", "#", ".", ".", ".", "."),
    };

    private static SKBitmap Pattern(params string[] rows)
    {
        var bitmap = new SKBitmap(rows[0].Length, rows.Length);
        for (var y = 0; y < rows.Length; y++)
        {
            for (var x = 0; x < rows[0].Length; x++)
                bitmap.SetPixel(x, y, rows[y][x] == '#' ? SKColors.Black : SKColors.White);
        }

        // Shared by every render, which may run at the same time.
        bitmap.SetImmutable();
        return bitmap;
    }

    // The pattern stays aligned to printer dots however the canvas is scaled, so it never blurs.
    private static SKPaint Ink(SKCanvas canvas, Tone tone)
    {
        var paint = new SKPaint { IsAntialias = false, Color = tone == Tone.White ? SKColors.White : SKColors.Black };
        if (!Patterns.TryGetValue(tone, out var pattern))
            return paint;

        canvas.TotalMatrix.TryInvert(out var toDots);
        using var shader = SKShader.CreateBitmap(pattern, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, toDots);
        paint.Shader = shader;
        if (tone is Tone.Shade or Tone.Lines)
            paint.BlendMode = SKBlendMode.Multiply;

        return paint;
    }

    public static SKPath Shape(string svg) =>
        SKPath.ParseSvgPathData(svg) ?? throw new ArgumentException($"Not an SVG path: {svg}", nameof(svg));

    public static SKPath Oval(double x, double y, double rx, double ry = -1, double tilt = 0)
    {
        var (width, height) = ((float)rx, (float)(ry < 0 ? rx : ry));
        using var builder = new SKPathBuilder();
        builder.AddOval(new SKRect(-width, -height, width, height));
        var path = builder.Detach();
        path.Transform(SKMatrix.CreateRotation((float)tilt).PostConcat(SKMatrix.CreateTranslation((float)x, (float)y)));
        return path;
    }

    private static SKPath Polygon(params (double X, double Y)[] points)
    {
        using var builder = new SKPathBuilder();
        builder.MoveTo((float)points[0].X, (float)points[0].Y);
        foreach (var (x, y) in points.Skip(1))
            builder.LineTo((float)x, (float)y);

        builder.Close();
        return builder.Detach();
    }

    public static void Paint(SKCanvas canvas, SKPath path, Tone tone)
    {
        using var ink = Ink(canvas, tone);
        canvas.DrawPath(path, ink);
    }

    public static void Outline(SKCanvas canvas, SKPath path, double width = 2.4, bool white = false)
    {
        using var pen = new SKPaint
        {
            Color = white ? SKColors.White : SKColors.Black,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = (float)width,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round
        };
        canvas.DrawPath(path, pen);
    }

    public static void Line(SKCanvas canvas, string svg, double width = 2.4, bool white = false)
    {
        using var path = Shape(svg);
        Outline(canvas, path, width, white);
    }

    // An inked shape: a flat tone, a shadow of the given depth on the lower right, a lit rim on the upper left
    // (dark tones only) and an ink line. The dashboard's art is built from the same call. Disposes the path.
    public static void P(SKCanvas canvas, SKPath path, Tone tone, double shadow = 7, double rim = 3, double line = 2.4)
    {
        using var owned = path;
        var dark = tone is Tone.Hatch or Tone.Dense or Tone.Black;

        Paint(canvas, path, tone);
        if (shadow > 0)
            PaintEdge(canvas, path, -shadow, -shadow * .6, dark ? Tone.Black : Tone.Shade);
        if (rim > 0 && dark)
            PaintEdge(canvas, path, rim, rim * .8, Tone.White);
        if (line > 0)
            Outline(canvas, path, line);
    }

    public static void P(SKCanvas canvas, string svg, Tone tone, double shadow = 7, double rim = 3, double line = 2.4) =>
        P(canvas, Shape(svg), tone, shadow, rim, line);

    // Paints the part of the shape that is left uncovered when a copy of it is moved by (dx, dy).
    private static void PaintEdge(SKCanvas canvas, SKPath path, double dx, double dy, Tone tone)
    {
        using var moved = new SKPath(path);
        moved.Transform(SKMatrix.CreateTranslation((float)dx, (float)dy));
        using var ink = Ink(canvas, tone);

        canvas.Save();
        canvas.ClipPath(path);
        canvas.ClipPath(moved, SKClipOperation.Difference);
        canvas.DrawPaint(ink);
        canvas.Restore();
    }

    public static void Dot(SKCanvas canvas, double x, double y, double rx, Tone tone = Tone.Black, double ry = -1)
    {
        using var path = Oval(x, y, rx, ry);
        Paint(canvas, path, tone);
    }

    public static void Ring(SKCanvas canvas, double x, double y, double radius, double width)
    {
        using var path = Oval(x, y, radius);
        Outline(canvas, path, width);
    }

    public static void Eyes(SKCanvas canvas, double left, double right, double y, double radius = 3)
    {
        foreach (var x in new[] { left, right })
        {
            Dot(canvas, x, y, radius, Tone.Black, radius * 1.35);
            Dot(canvas, x - radius * .3, y - radius * .5, radius * .42, Tone.White);
        }
    }

    // A four-pointed star.
    public static void Star(SKCanvas canvas, double x, double y, double radius, Tone tone)
    {
        var points = Enumerable.Range(0, 8).Select(i =>
        {
            var reach = i % 2 == 0 ? radius : radius * .32;
            return (x + Math.Sin(i * Math.PI / 4) * reach, y - Math.Cos(i * Math.PI / 4) * reach);
        });

        using var path = Polygon([.. points]);
        Paint(canvas, path, tone);
    }

    // Rays that widen outwards, every second one shorter.
    public static void Rays(SKCanvas canvas, double x, double y, double from, double to, int count, double halfWidth)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = i * 2 * Math.PI / count;
            var reach = i % 2 == 0 ? to : from + (to - from) * .6;
            using var ray = Polygon(
                (x + Math.Cos(angle) * from, y + Math.Sin(angle) * from),
                (x + Math.Cos(angle - halfWidth) * reach, y + Math.Sin(angle - halfWidth) * reach),
                (x + Math.Cos(angle + halfWidth) * reach, y + Math.Sin(angle + halfWidth) * reach));
            Paint(canvas, ray, Tone.Black);
        }
    }

    // Puffs along a flat base, with the shading lines of an engraving underneath.
    public static void Cloud(SKCanvas canvas, double x, double y, double width, double height, int seed, bool inked = true)
    {
        var random = Rng(seed);
        var puffs = Math.Max(2, (int)Math.Round(width / (height * .62)));
        var cloud = Oval(x, y, width / 2, height * .22);

        for (var i = 0; i < puffs; i++)
        {
            var across = i / (puffs - 1.0) * 2 - 1;
            var radius = height * (.26 + .3 * Math.Sqrt(1 - across * across * .9)) * (.85 + random() * .3);
            using var puff = Oval(x + across * (width / 2 - height * .3), y - radius * .35, radius * 1.1, radius);
            using var smaller = cloud;
            cloud = smaller.Op(puff, SKPathOp.Union) ?? new SKPath(smaller);
        }

        using (cloud)
        {
            Paint(canvas, cloud, Tone.White);
            if (!inked)
                return;

            PaintEdge(canvas, cloud, -height * .06, -height * .16, Tone.Lines);
            Outline(canvas, cloud, 3);
        }
    }

    // The generator the dashboard art uses, so the ground looks alike.
    public static Func<double> Rng(int seed) => () => (seed = (int)((seed * 9301L + 49297) % 233280)) / 233280.0;

    // Floating ground of size x size tiles; (x, y) is the middle of its top.
    public static void Island(SKCanvas canvas, double x, double y, double tileWidth, Ground ground, int seed, int size = 3, double depth = 1, double line = 3)
    {
        var random = Rng(seed);
        for (var i = 0; i < size; i++)
        {
            for (var j = 0; j < size; j++)
            {
                var drop = tileWidth * (.42 + (i + j) * .17 * depth - Math.Abs(i - j) * .1 + random() * .16);
                canvas.Save();
                canvas.Translate((float)(x + (i - j) * tileWidth / 2), (float)(y + (i + j - (size - 1)) * tileWidth / 4));
                Tile(canvas, tileWidth, ground, drop, (int)(random() * 9e4), line);
                canvas.Restore();
            }
        }
    }

    // A far-away island: one small tile with a tree on it.
    public static void DistantIsland(SKCanvas canvas, float x, float y, float size)
    {
        Island(canvas, x, y, size * 1.7, Ground.Grass, 5, size: 1, line: 2.4);
        AloftArt.Prop(canvas, AloftArt.Tree, x, y + 3, size);
    }

    // One tile: a diamond top, a lip, then hanging rock down to drop. (0, 0) is the middle of the top.
    private static void Tile(SKCanvas canvas, double width, Ground ground, double drop, int seed, double line)
    {
        var random = Rng(seed);
        double a = width / 2, b = width / 4, lip = width * .13;
        double Jitter() => (random() - .5) * width * .035;

        (double X, double Y) left = (-a + Jitter(), Jitter());
        (double X, double Y) back = (Jitter(), -b + Jitter());
        (double X, double Y) right = (a + Jitter(), Jitter());
        (double X, double Y) front = (Jitter(), b + Jitter());
        var tip = (random() - .5) * width * .2;
        var (lowLeft, lowRight, lowFront) = ((left.X, left.Y + lip), (right.X, right.Y + lip), (front.X, front.Y + lip));

        using (var rock = Polygon(lowLeft, (-a * .74, drop * .42), (-a * .5, drop * .5), (-a * .3 + tip, drop * .84), (tip, drop),
            (a * .3 + tip, drop * .74), (a * .52, drop * .55), (a * .78, drop * .34), lowRight, lowFront))
        using (var shaded = Polygon(lowFront, (tip, drop), (a * .3 + tip, drop * .74), (a * .52, drop * .55), (a * .78, drop * .34), lowRight))
        {
            Paint(canvas, rock, Tone.Hatch);
            Paint(canvas, shaded, Tone.Black);
            for (var i = 0; i < 3; i++)
            {
                double x = -a * (.68 - i * .2), y = b * (.6 + i * .3) + lip;
                Line(canvas, Svg($"M{x} {y}L{x + 3} {y + width * .12}"), line, white: true);
            }

            Outline(canvas, rock, line);
        }

        P(canvas, Polygon(left, front, lowFront, lowLeft), Tone.Dots, 0, 0, line);
        P(canvas, Polygon(front, right, lowRight, lowFront), Tone.Dense, 0, 0, line);

        using var top = Polygon(left, back, right, front);
        Paint(canvas, top, Tone.White);
        canvas.Save();
        canvas.ClipPath(top, SKClipOperation.Intersect, true);
        switch (ground)
        {
            case Ground.Cobble:
                for (var i = 0; i < 16; i++)
                {
                    int u = i / 4, v = i % 4;
                    using var stone = Oval((u - v) * a / 4 + Jitter(), (u + v - 3) * b / 4 + Jitter(), width * .1, width * .05);
                    if (random() > .72)
                        Paint(canvas, stone, Tone.Dots);
                    Outline(canvas, stone, 1.8);
                }

                break;
            case Ground.Plank:
                for (var i = 1; i < 5; i++)
                    Line(canvas, Svg($"M{-a + a * i / 5} {b * i / 5}L{a * i / 5} {-b + b * i / 5}"), 2);

                break;
            case Ground.Grass:
                for (var i = 0; i < 12; i++)
                {
                    double x = (random() * 2 - 1) * a * .7, y = (random() * 2 - 1) * b * .6;
                    Line(canvas, Svg($"M{x} {y}l-3 -6M{x + 3} {y}l1 -8M{x + 6} {y}l4 -5"), 1.8);
                }

                break;
        }

        canvas.Restore();
        Outline(canvas, top, line);

        if (ground != Ground.Grass)
            return;

        // Blades hanging over the front edges.
        for (var i = 0; i < 9; i++)
        {
            double along = random(), side = random() > .5 ? 1 : -1;
            Line(canvas, Svg($"M{side * a * (1 - along)} {b * along}q1 4 {side * 2} {6 + random() * 6}"));
        }
    }

    // Path data always needs decimal points, whatever the computer's language.
    public static string Svg(FormattableString path) => FormattableString.Invariant(path);
}

internal enum Ground
{
    Grass,
    Cobble,
    Plank
}
