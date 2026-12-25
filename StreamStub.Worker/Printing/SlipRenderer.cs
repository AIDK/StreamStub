using SkiaSharp;

namespace StreamStub.Worker.Printing;

// Chooses a style for each slip at random, never the same one twice in a row.
// Holiday styles (if any) replace the everyday ones on 25 December (seasonal) and 1 January (newYear),
// judged by the clock when the slip is picked.
public sealed class SlipRenderer(IReadOnlyList<ISlipStyle> styles, Random? random = null, IReadOnlyList<ISlipStyle>? seasonal = null, TimeProvider? clock = null, IReadOnlyList<ISlipStyle>? newYear = null)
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

    public IReadOnlyList<ISlipStyle> NewYearStyles { get; } = newYear ?? [];

    // Christmas Day in the local time zone.
    public bool IsChristmas() => _clock.GetLocalNow() is { Month: 12, Day: 25 };

    // New Year's Day in the local time zone.
    public bool IsNewYearsDay() => _clock.GetLocalNow() is { Month: 1, Day: 1 };

    public ISlipStyle Pick()
    {
        lock (_gate)
        {
            var pool = TodaysPool();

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

    private IReadOnlyList<ISlipStyle> TodaysPool()
    {
        if (SeasonalStyles.Count > 0 && IsChristmas())
            return SeasonalStyles;

        if (NewYearStyles.Count > 0 && IsNewYearsDay())
            return NewYearStyles;

        return Styles;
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
