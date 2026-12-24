using SkiaSharp;

namespace StreamStub.Worker.Printing;

// Chooses a style for each slip at random, never the same one twice in a row.
// Seasonal styles (if any) join the pool only on 25 December, judged by the clock when the slip is picked.
public sealed class SlipRenderer(IReadOnlyList<ISlipStyle> styles, Random? random = null, IReadOnlyList<ISlipStyle>? seasonal = null, TimeProvider? clock = null)
{
    // 72 mm of print width at 203 dpi.
    public const int Width = 576;

    private readonly Random _random = random ?? Random.Shared;
    private readonly Lock _gate = new();
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private ISlipStyle? _last;

    public IReadOnlyList<ISlipStyle> Styles { get; } = styles.Count > 0
        ? styles
        : throw new ArgumentException("At least one slip style is needed.", nameof(styles));

    public IReadOnlyList<ISlipStyle> SeasonalStyles { get; } = seasonal ?? [];

    // Christmas Day in the local time zone.
    public bool IsChristmas() => _clock.GetLocalNow() is { Month: 12, Day: 25 };

    public ISlipStyle Pick()
    {
        lock (_gate)
        {
            var pool = SeasonalStyles.Count > 0 && IsChristmas() ? [.. Styles, .. SeasonalStyles] : Styles;

            var last = _last is null ? -1 : IndexOf(pool, _last);
            int index;
            if (last < 0 || pool.Count == 1)
            {
                index = _random.Next(pool.Count);
            }
            else
            {
                // Pick from the other styles: draw among n-1 and step over the one used last time.
                index = _random.Next(pool.Count - 1);
                if (index >= last)
                    index++;
            }

            _last = pool[index];
            return pool[index];
        }
    }

    private static int IndexOf(IReadOnlyList<ISlipStyle> pool, ISlipStyle style)
    {
        for (var i = 0; i < pool.Count; i++)
        {
            if (ReferenceEquals(pool[i], style))
                return i;
        }

        return -1;
    }

    public static void SavePng(SKBitmap bitmap, string path)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, data.ToArray());
    }
}
