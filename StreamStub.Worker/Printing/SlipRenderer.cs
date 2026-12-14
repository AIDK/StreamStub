using SkiaSharp;

namespace StreamStub.Worker.Printing;

// Chooses a style for each slip at random, never the same one twice in a row.
public sealed class SlipRenderer(IReadOnlyList<ISlipStyle> styles, Random? random = null)
{
    // 72 mm of print width at 203 dpi.
    public const int Width = 576;

    private readonly Random _random = random ?? Random.Shared;
    private readonly Lock _gate = new();
    private int _last = -1;

    public IReadOnlyList<ISlipStyle> Styles { get; } = styles.Count > 0
        ? styles
        : throw new ArgumentException("At least one slip style is needed.", nameof(styles));

    public ISlipStyle Pick()
    {
        lock (_gate)
        {
            int index;
            if (_last < 0 || Styles.Count == 1)
            {
                index = _random.Next(Styles.Count);
            }
            else
            {
                // Pick from the other styles: draw among n-1 and step over the one used last time.
                index = _random.Next(Styles.Count - 1);
                if (index >= _last)
                    index++;
            }

            _last = index;
            return Styles[index];
        }
    }

    public static void SavePng(SKBitmap bitmap, string path)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, data.ToArray());
    }
}
