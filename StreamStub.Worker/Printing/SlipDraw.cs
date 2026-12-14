using QRCoder;
using SkiaSharp;

namespace StreamStub.Worker.Printing;

// Drawing helpers shared by every slip style. Everything is pure black on white: the printer only prints black dots.
internal static class SlipDraw
{
    public const int Margin = 22;

    public static float MeasureText(SKTypeface face, float size, string text)
    {
        using var font = new SKFont(face, size);
        return font.MeasureText(text);
    }

    // With maxWidth the text shrinks to fit, then ends in an ellipsis if it still does not. Returns the y where the next block can start.
    public static float Text(SKCanvas canvas, string text, SKTypeface face, float size, float x, float top, SKTextAlign align, float maxWidth = 0, bool inverse = false)
    {
        using var font = new SKFont(face, size);
        if (maxWidth > 0)
        {
            while (font.Size > 14 && font.MeasureText(text) > maxWidth)
                font.Size -= 2;

            text = Ellipsize(font, text, maxWidth);
        }

        var metrics = font.Metrics;
        var baseline = top - metrics.Ascent;

        using var paint = new SKPaint { Color = inverse ? SKColors.White : SKColors.Black, IsAntialias = true };
        canvas.DrawText(text, x, baseline, align, font, paint);

        return baseline + metrics.Descent;
    }

    // Wraps the text, shrinking from maxSize until it fits the allowed number of lines within maxWidth.
    public static float Fitted(SKCanvas canvas, SKTypeface face, string text, float top, float x, SKTextAlign align, float maxWidth, float maxSize, float minSize, int maxLines, bool inverse = false)
    {
        var size = maxSize;
        var lines = Wrap(text, face, size, maxWidth, breakLongWords: false);

        while (size > minSize && (lines.Count > maxLines || !FitsWidth(lines, face, size, maxWidth)))
        {
            size -= 2;
            lines = Wrap(text, face, size, maxWidth, breakLongWords: false);
        }

        var y = top;
        foreach (var line in lines)
            y = Text(canvas, line, face, size, x, y, align, maxWidth, inverse);

        return y;
    }

    public static float Paragraph(SKCanvas canvas, string text, SKTypeface face, float size, float x, float top, float width, int maxLines, SKTextAlign align = SKTextAlign.Left, float gap = 1)
    {
        var y = top;
        foreach (var line in Wrap(text, face, size, width, breakLongWords: true).Take(maxLines))
            y = Text(canvas, line, face, size, x, y, align) + gap;

        return y;
    }

    public static bool FitsWidth(List<string> lines, SKTypeface face, float size, float maxWidth)
    {
        using var font = new SKFont(face, size);
        return lines.All(line => font.MeasureText(line) <= maxWidth);
    }

    public static List<string> Wrap(string text, SKTypeface face, float size, float maxWidth, bool breakLongWords)
    {
        using var font = new SKFont(face, size);
        var lines = new List<string>();
        var current = "";

        foreach (var word in text.Split(' '))
        {
            var attempt = current.Length == 0 ? word : $"{current} {word}";
            if (current.Length > 0 && font.MeasureText(attempt) > maxWidth)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = attempt;
            }

            while (breakLongWords && current.Length > 1 && font.MeasureText(current) > maxWidth)
            {
                var fit = current.Length - 1;
                while (fit > 1 && font.MeasureText(current[..fit]) > maxWidth)
                    fit--;

                lines.Add(current[..fit]);
                current = current[fit..];
            }
        }

        lines.Add(current);
        return lines;
    }

    private static string Ellipsize(SKFont font, string text, float maxWidth)
    {
        if (font.MeasureText(text) <= maxWidth)
            return text;

        var length = text.Length;
        while (length > 1 && font.MeasureText(text[..length] + "…") > maxWidth)
            length--;

        return text[..length].TrimEnd() + "…";
    }

    // Whole-pixel modules keep the edges sharp once the slip is converted to black and white.
    public static float Qr(SKCanvas canvas, string text, float centreX, float top, float size)
    {
        const int quiet = 4;

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        var matrix = data.ModuleMatrix;

        // The matrix includes a quiet zone; the surrounding layout provides the white space instead.
        var count = matrix.Count - 2 * quiet;
        var module = Math.Max(1, (int)(size / count));
        var total = module * count;
        var left = (int)(centreX - total / 2f);

        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = false };
        for (var row = 0; row < count; row++)
        {
            for (var col = 0; col < count; col++)
            {
                if (matrix[row + quiet][col + quiet])
                    canvas.DrawRect(left + col * module, top + row * module, module, module, paint);
            }
        }

        return top + total;
    }

    public static void Fill(SKCanvas canvas, float x, float y, float width, float height)
    {
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = false };
        canvas.DrawRect(x, y, width, height, paint);
    }

    public static void Dashed(SKCanvas canvas, float y, float left, float right, float thickness, float dash = 10, float gap = 8)
    {
        using var effect = SKPathEffect.CreateDash([dash, gap], 0);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = false, StrokeWidth = thickness, Style = SKPaintStyle.Stroke, PathEffect = effect };
        canvas.DrawLine(left, y, right, y, paint);
    }

    public static void Stroke(SKCanvas canvas, SKPath path, float thickness)
    {
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true, StrokeWidth = thickness, Style = SKPaintStyle.Stroke };
        canvas.DrawPath(path, paint);
    }

    public static void StrokeRect(SKCanvas canvas, SKRect rect, float thickness)
    {
        using var builder = new SKPathBuilder();
        builder.AddRect(rect);
        using var path = builder.Detach();
        Stroke(canvas, path, thickness);
    }

    public static SKBitmap Crop(SKBitmap source, int height)
    {
        var result = new SKBitmap(SlipRenderer.Width, height);
        using var canvas = new SKCanvas(result);
        canvas.DrawBitmap(source, 0, 0, new SKSamplingOptions());
        return result;
    }
}
