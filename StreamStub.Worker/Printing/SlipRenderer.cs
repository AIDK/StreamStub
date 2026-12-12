using System.Globalization;
using QRCoder;
using SkiaSharp;

namespace StreamStub.Worker.Printing;

// Newspaper front page: dated header, masthead, a headline that shrinks to fit, a short "article" and a QR code.
public sealed class SlipRenderer(TimeZoneInfo? timeZone = null)
{
    // 72 mm of print width at 203 dpi.
    public const int Width = 576;

    private const int Margin = 22;
    private const int MaxHeight = 1400;
    private const int ColumnWidth = 290;
    private const int DividerX = 325;
    private const int QrSize = 200;
    private const int BottomPadding = 40;
    private const int HeadlineMaxSize = 58;
    private const int HeadlineMinSize = 20;
    private const int HeadlineMaxLines = 3;
    private const int BodyMaxLines = 9;

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private readonly TimeZoneInfo _timeZone = timeZone ?? TimeZoneInfo.Local;

    public SKBitmap Render(Slip slip)
    {
        var start = TimeZoneInfo.ConvertTime(slip.StartedAt, _timeZone);
        var time = start.ToString("HH:mm", Culture);

        using var tall = new SKBitmap(Width, MaxHeight);
        using var canvas = new SKCanvas(tall);
        canvas.Clear(SKColors.White);
        using var fonts = new Fonts();

        var y = 18f;
        DrawText(canvas, start.ToString("ddd d MMMM yyyy", Culture), fonts.Italic, 22, Margin, y, SKTextAlign.Left);
        DrawText(canvas, $"{time} EDITION", fonts.Italic, 22, Width - Margin, y, SKTextAlign.Right);
        y = DoubleRule(canvas, y + 34) + 10;
        y = DrawText(canvas, "THE STREAM TIMES", fonts.Masthead, 56, Width / 2f, y, SKTextAlign.Center, Width - 30) + 6;
        y = DoubleRule(canvas, y) + 16;

        y = DrawHeadline(canvas, fonts.Headline, $"{slip.StreamerName.ToUpperInvariant()} GOES LIVE", y) + 8;

        var subhead = HasGame(slip) ? $"Fans rush to follow {slip.GameName} broadcast" : "Fans rush to follow the broadcast";
        y = DrawText(canvas, subhead, fonts.Italic, 28, Width / 2f, y, SKTextAlign.Center, Width - 2 * Margin) + 14;
        FillRect(canvas, Margin, y, Width - 2 * Margin, 2);
        y += 18;

        var columnTop = y;
        var bodyBottom = DrawBody(canvas, fonts.Body, BuildBody(slip, time, start.ToString("dddd", Culture)), columnTop);

        var qrBottom = DrawQr(canvas, slip.Url, 445, columnTop, QrSize);
        var labelBottom = DrawText(canvas, "SCAN TO READ MORE", fonts.Label, 22, 445, qrBottom + 8, SKTextAlign.Center, Width - Margin - 336);

        var bottom = Math.Max(bodyBottom, labelBottom) + 14;
        FillRect(canvas, DividerX, columnTop, 2, bottom - columnTop - 6);
        y = DoubleRule(canvas, bottom) + BottomPadding;

        return Crop(tall, Math.Min(MaxHeight, (int)MathF.Ceiling(y)));
    }

    public static void SavePng(SKBitmap bitmap, string path)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, data.ToArray());
    }

    private static bool HasGame(Slip slip) => !string.IsNullOrWhiteSpace(slip.GameName);

    private static string BuildBody(Slip slip, string time, string weekday)
    {
        var playing = HasGame(slip) ? $" Playing {slip.GameName}." : "";
        return $"TWITCH — {slip.StreamerName} began broadcasting at {time} on {weekday}.{playing} Readers may follow the story live by scanning the code.";
    }

    // Shrinks the headline until it fits the allowed number of lines within the margins.
    private static float DrawHeadline(SKCanvas canvas, SKTypeface face, string text, float top)
    {
        var maxWidth = Width - 2 * Margin;
        var size = (float)HeadlineMaxSize;
        var lines = Wrap(text, face, size, maxWidth, breakLongWords: false);

        while (size > HeadlineMinSize && (lines.Count > HeadlineMaxLines || !FitsWidth(lines, face, size, maxWidth)))
        {
            size -= 2;
            lines = Wrap(text, face, size, maxWidth, breakLongWords: false);
        }

        var y = top;
        foreach (var line in lines)
            y = DrawText(canvas, line, face, size, Width / 2f, y, SKTextAlign.Center, maxWidth);

        return y;
    }

    private static float DrawBody(SKCanvas canvas, SKTypeface face, string text, float top)
    {
        var y = top;
        foreach (var line in Wrap(text, face, 24, ColumnWidth, breakLongWords: true).Take(BodyMaxLines))
            y = DrawText(canvas, line, face, 24, Margin, y, SKTextAlign.Left) + 1;

        return y;
    }

    private static bool FitsWidth(List<string> lines, SKTypeface face, float size, float maxWidth)
    {
        using var font = new SKFont(face, size);
        return lines.All(line => font.MeasureText(line) <= maxWidth);
    }

    private static List<string> Wrap(string text, SKTypeface face, float size, float maxWidth, bool breakLongWords)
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

    // With maxWidth the text shrinks to fit, then ends in an ellipsis if it still does not. Returns the y where the next block can start.
    private static float DrawText(SKCanvas canvas, string text, SKTypeface face, float size, float x, float top, SKTextAlign align, float maxWidth = 0)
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

        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        canvas.DrawText(text, x, baseline, align, font, paint);

        return baseline + metrics.Descent;
    }

    // Whole-pixel modules keep the edges sharp once the slip is converted to black and white.
    private static float DrawQr(SKCanvas canvas, string text, float centreX, float top, float size)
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

    private static float DoubleRule(SKCanvas canvas, float y)
    {
        FillRect(canvas, Margin, y, Width - 2 * Margin, 6);
        FillRect(canvas, Margin, y + 11, Width - 2 * Margin, 2);
        return y + 13;
    }

    private static void FillRect(SKCanvas canvas, float x, float y, float width, float height)
    {
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = false };
        canvas.DrawRect(x, y, width, height, paint);
    }

    private static SKBitmap Crop(SKBitmap source, int height)
    {
        var result = new SKBitmap(Width, height);
        using var canvas = new SKCanvas(result);
        canvas.DrawBitmap(source, 0, 0, new SKSamplingOptions());
        return result;
    }

    private sealed class Fonts : IDisposable
    {
        public SKTypeface Masthead { get; } = SKTypeface.FromFamilyName("Times New Roman", SKFontStyle.Bold);
        public SKTypeface Headline { get; } = SKTypeface.FromFamilyName("Georgia", SKFontStyle.Bold);
        public SKTypeface Body { get; } = SKTypeface.FromFamilyName("Georgia");
        public SKTypeface Italic { get; } = SKTypeface.FromFamilyName("Georgia", SKFontStyle.Italic);
        public SKTypeface Label { get; } = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold);

        public void Dispose()
        {
            Masthead.Dispose();
            Headline.Dispose();
            Body.Dispose();
            Italic.Dispose();
            Label.Dispose();
        }
    }
}
