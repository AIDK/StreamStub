using SkiaSharp;
using StreamStub.Worker.Printing;

namespace StreamStub.Tests;

// Checks that hold for every slip style.
public class SlipStyleTests
{
    private static readonly DateTimeOffset Started = new(2026, 3, 14, 18, 30, 0, TimeSpan.Zero);

    public static TheoryData<string> StyleNames() => new(EveryName());

    public static TheoryData<string> StyleNamesWithMargins() => new(EveryName().Where(n => !n.StartsWith("aloft")));

    private static IEnumerable<string> EveryName() => SlipStyles.All().Concat(SlipStyles.Seasonal()).Concat(SlipStyles.NewYear())
        .Concat(Enum.GetValues<AloftHat>().SelectMany(hat => SlipStyles.Aloft(hat: hat))).Select(s => s.Name);

    private static Slip SampleSlip(string name = "Some Streamer", string game = "Elden Ring") =>
        new(name, Started, "https://twitch.tv/some_streamer", game);

    private static ISlipStyle Style(string name) => SlipStyles.Select(name, TimeZoneInfo.Utc).Single();

    private static int DarkPixels(SKBitmap bitmap, int left, int top, int right, int bottom)
    {
        var count = 0;
        for (var y = top; y < bottom; y++)
        {
            for (var x = left; x < right; x++)
            {
                if (bitmap.GetPixel(x, y).Red < 128)
                    count++;
            }
        }

        return count;
    }

    private static void AssertSideMarginsAreClear(SKBitmap bitmap)
    {
        Assert.Equal(0, DarkPixels(bitmap, 0, 0, 8, bitmap.Height));
        Assert.Equal(0, DarkPixels(bitmap, bitmap.Width - 8, 0, bitmap.Width, bitmap.Height));
    }

    [Fact]
    public void There_are_at_least_three_distinct_styles()
    {
        var names = SlipStyles.All().Select(s => s.Name).ToList();

        Assert.True(names.Count >= 3);
        Assert.Equal(names.Count, names.Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(StyleNames))]
    public void The_slip_is_exactly_the_printable_width(string style)
    {
        using var bitmap = Style(style).Render(SampleSlip());

        Assert.Equal(SlipRenderer.Width, bitmap.Width);
    }

    [Theory]
    [MemberData(nameof(StyleNames))]
    public void The_slip_is_cropped_to_its_content(string style)
    {
        using var bitmap = Style(style).Render(SampleSlip());

        Assert.InRange(bitmap.Height, 400, 1399);
    }

    [Theory]
    [MemberData(nameof(StyleNames))]
    public void The_slip_has_a_white_background_with_dark_content(string style)
    {
        using var bitmap = Style(style).Render(SampleSlip());

        Assert.Equal(SKColors.White, bitmap.GetPixel(0, bitmap.Height - 1));
        Assert.True(DarkPixels(bitmap, 0, 0, bitmap.Width, bitmap.Height) > 1000);
    }

    [Theory]
    [MemberData(nameof(StyleNames))]
    public void The_slip_carries_a_scannable_sized_qr_code(string style)
    {
        // A QR code is a dense dark block; the slip's lower half always holds one.
        using var bitmap = Style(style).Render(SampleSlip());

        var lowerHalf = DarkPixels(bitmap, 60, bitmap.Height / 2, bitmap.Width - 60, bitmap.Height - 40);
        Assert.True(lowerHalf > 5000);
    }

    [Theory]
    [MemberData(nameof(StyleNames))]
    public void A_missing_game_still_renders_a_complete_slip(string style)
    {
        using var withGame = Style(style).Render(SampleSlip());
        using var withoutGame = Style(style).Render(SampleSlip(game: ""));

        Assert.Equal(SlipRenderer.Width, withoutGame.Width);
        Assert.True(DarkPixels(withoutGame, 0, 0, withoutGame.Width, withoutGame.Height) > 1000);
        Assert.False(withGame.Bytes.SequenceEqual(withoutGame.Bytes));
    }

    [Theory]
    [MemberData(nameof(StyleNamesWithMargins))]
    public void The_longest_twitch_display_name_still_renders_within_the_width(string style)
    {
        using var bitmap = Style(style).Render(SampleSlip(new string('W', 25)));

        Assert.Equal(SlipRenderer.Width, bitmap.Width);
        AssertSideMarginsAreClear(bitmap);
    }

    [Theory]
    [MemberData(nameof(StyleNamesWithMargins))]
    public void A_long_game_name_does_not_overflow_the_margins(string style)
    {
        using var bitmap = Style(style).Render(SampleSlip(game: "The Legend of Zelda: Tears of the Kingdom Collector's Edition"));

        AssertSideMarginsAreClear(bitmap);
    }

    [Theory]
    [MemberData(nameof(StyleNamesWithMargins))]
    public void A_game_made_of_one_unbroken_word_does_not_overflow_the_margins(string style)
    {
        using var bitmap = Style(style).Render(SampleSlip(game: new string('x', 80)));

        AssertSideMarginsAreClear(bitmap);
    }

    [Theory]
    [MemberData(nameof(StyleNames))]
    public void Different_japanese_names_draw_different_glyphs_not_identical_empty_boxes(string style)
    {
        // Needs an installed font with Japanese glyphs, as Windows has.
        if (SKFontManager.Default.MatchCharacter('ゆ') is null)
            return;

        using var first = Style(style).Render(SampleSlip("ゆうた"));
        using var second = Style(style).Render(SampleSlip("あいう"));

        Assert.False(first.Bytes.SequenceEqual(second.Bytes));
    }

    [Theory]
    [MemberData(nameof(StyleNames))]
    public void A_name_no_font_can_draw_falls_back_to_the_login(string style)
    {
        // Private-use code points have no glyphs in any installed font.
        using var unprintable = Style(style).Render(SampleSlip(""));
        using var login = Style(style).Render(SampleSlip("some_streamer"));

        Assert.True(unprintable.Bytes.SequenceEqual(login.Bytes));
    }

    [Theory]
    [MemberData(nameof(StyleNames))]
    public void A_game_no_font_can_draw_is_left_out(string style)
    {
        using var unprintable = Style(style).Render(SampleSlip(game: ""));
        using var none = Style(style).Render(SampleSlip(game: ""));

        Assert.True(unprintable.Bytes.SequenceEqual(none.Bytes));
    }

    [Fact]
    public void Every_style_looks_different_for_the_same_slip()
    {
        var renders = EveryName().Select(name => Style(name).Render(SampleSlip())).ToList();
        try
        {
            for (var i = 0; i < renders.Count; i++)
            {
                for (var j = i + 1; j < renders.Count; j++)
                    Assert.False(renders[i].Bytes.SequenceEqual(renders[j].Bytes));
            }
        }
        finally
        {
            renders.ForEach(r => r.Dispose());
        }
    }

    [Fact]
    public void There_are_three_christmas_styles_with_their_own_names()
    {
        var seasonal = SlipStyles.Seasonal().Select(s => s.Name).ToList();
        var everyday = SlipStyles.All().Select(s => s.Name).ToList();

        Assert.Equal(["xmas-tree", "xmas-card", "xmas-gift"], seasonal);
        Assert.Empty(seasonal.Intersect(everyday));
    }

    [Fact]
    public void There_are_four_new_year_styles_with_their_own_names()
    {
        var newYear = SlipStyles.NewYear().Select(s => s.Name).ToList();
        var others = SlipStyles.All().Concat(SlipStyles.Seasonal()).Select(s => s.Name).ToList();

        Assert.Equal(["newyear-fireworks", "newyear-toast", "newyear-countdown", "newyear-confetti"], newYear);
        Assert.Empty(newYear.Intersect(others));
    }

    [Theory]
    [InlineData(2026, 12, 31, 2027)]
    [InlineData(2027, 1, 1, 2027)]
    [InlineData(2027, 6, 15, 2027)]
    public void The_new_year_greeted_is_the_coming_one_for_a_december_start(int year, int month, int day, int expected)
    {
        Assert.Equal(expected, NewYearDraw.Year(new DateTimeOffset(year, month, day, 23, 50, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void The_newspaper_style_keeps_the_qr_code_in_the_right_hand_column()
    {
        using var bitmap = Style("newspaper").Render(SampleSlip());

        var rightColumnDark = DarkPixels(bitmap, 340, bitmap.Height / 2, bitmap.Width - 22, bitmap.Height - 100);
        Assert.True(rightColumnDark > 5000);
    }

    [Fact]
    public void The_time_is_shown_in_the_configured_time_zone()
    {
        var plusTwo = TimeZoneInfo.CreateCustomTimeZone("plus2", TimeSpan.FromHours(2), "plus2", "plus2");
        var slip = SampleSlip();

        foreach (var name in EveryName())
        {
            using var utc = SlipStyles.Select(name, TimeZoneInfo.Utc).Single().Render(slip);
            using var shifted = SlipStyles.Select(name, plusTwo).Single().Render(slip);

            Assert.False(utc.Bytes.SequenceEqual(shifted.Bytes), name);
        }
    }
}
