using System.Globalization;
using QRCoder;
using SkiaSharp;

namespace StreamStub.Worker.Printing;

public sealed class SlipRenderer(TimeZoneInfo? timeZone = null)
{
    // 72 mm of print width at 203 dpi.
    public const int Width = 576;

    private const int Margin = 24;
    private const int MaxHeight = 1200;
    private const int QrSize = 300;
    private const int LineGap = 10;
    private const int SectionGap = 20;
    private const int BottomPadding = 48;

    private readonly TimeZoneInfo _timeZone = timeZone ?? TimeZoneInfo.Local;

    public SKBitmap Render(Slip slip)
    {
        using var tall = new SKBitmap(Width, MaxHeight);
        using var canvas = new SKCanvas(tall);
        canvas.Clear(SKColors.White);

        using var bold = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold);
        using var regular = SKTypeface.FromFamilyName("Segoe UI");

        var y = (float)Margin;
        y = DrawCentred(canvas, slip.StreamerName, bold, 52, 20, y);
        y = DrawCentred(canvas, "just went live", regular, 30, 30, y);
        y = DrawCentred(canvas, FormatStart(slip.StartedAt), regular, 30, 30, y) + SectionGap;
        y = DrawQr(canvas, slip.Url, y) + SectionGap;
        y = DrawCentred(canvas, DisplayUrl(slip.Url), regular, 26, 16, y);
        y += BottomPadding;

        return Crop(tall, Math.Min(MaxHeight, (int)MathF.Ceiling(y)));
    }

    public static void SavePng(SKBitmap bitmap, string path)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, data.ToArray());
    }

    private string FormatStart(DateTimeOffset startedAt) =>
        TimeZoneInfo.ConvertTime(startedAt, _timeZone).ToString("ddd d MMM, HH:mm", CultureInfo.InvariantCulture);

    private static string DisplayUrl(string url) => url.Replace("https://", "", StringComparison.OrdinalIgnoreCase);

    // Shrinks the text until it fits between the margins, then returns the y where the next block can start.
    private static float DrawCentred(SKCanvas canvas, string text, SKTypeface typeface, float size, float minSize, float top)
    {
        using var font = new SKFont(typeface, size);
        while (font.Size > minSize && font.MeasureText(text) > Width - 2 * Margin)
            font.Size = Math.Max(minSize, font.Size - 2);

        var metrics = font.Metrics;
        var baseline = top - metrics.Ascent;

        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        canvas.DrawText(text, Width / 2f, baseline, SKTextAlign.Center, font, paint);

        return baseline + metrics.Descent + LineGap;
    }

    // Whole-pixel modules keep the edges sharp once the slip is converted to black and white.
    private static float DrawQr(SKCanvas canvas, string text, float top)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        var matrix = data.ModuleMatrix;

        var module = Math.Max(1, QrSize / matrix.Count);
        var total = module * matrix.Count;
        var left = (Width - total) / 2;

        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = false };
        for (var row = 0; row < matrix.Count; row++)
        {
            for (var col = 0; col < matrix.Count; col++)
            {
                if (matrix[row][col])
                    canvas.DrawRect(left + col * module, top + row * module, module, module, paint);
            }
        }

        return top + total;
    }

    private static SKBitmap Crop(SKBitmap source, int height)
    {
        var result = new SKBitmap(Width, height);
        using var canvas = new SKCanvas(result);
        canvas.DrawBitmap(source, 0, 0, new SKSamplingOptions());
        return result;
    }
}
