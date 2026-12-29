using SkiaSharp;
using StreamStub.Worker.Printing;

namespace StreamStub.Tests;

// The renderer's job is choosing which style each slip gets.
public class SlipRendererTests
{
    private sealed class NamedStyle(string name) : ISlipStyle
    {
        public string Name => name;

        public SKBitmap Render(Slip slip) => new(SlipRenderer.Width, 10);
    }

    private static SlipRenderer Renderer(int count, int seed = 1) =>
        new(Enumerable.Range(0, count).Select(i => (ISlipStyle)new NamedStyle($"style{i}")).ToList(), new Random(seed));

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static FixedClock On(int month, int day, int hour = 12) => new(new DateTimeOffset(2026, month, day, hour, 0, 0, TimeSpan.Zero));

    private static SlipRenderer Seasonal(FixedClock clock, int seed = 1) =>
        new([new NamedStyle("plain0"), new NamedStyle("plain1")], new Random(seed), [new NamedStyle("xmas0"), new NamedStyle("xmas1")], clock);

    private static HashSet<string> PickedNames(SlipRenderer renderer, int count = 400) =>
        Enumerable.Range(0, count).Select(_ => renderer.Pick().Name).ToHashSet();

    [Fact]
    public void A_renderer_needs_at_least_one_style()
    {
        Assert.Throws<ArgumentException>(() => new SlipRenderer([]));
    }

    [Fact]
    public void With_a_single_style_that_style_is_always_used()
    {
        var renderer = Renderer(1);

        Assert.All(Enumerable.Range(0, 20), _ => Assert.Equal("style0", renderer.Pick().Name));
    }

    [Fact]
    public void The_same_style_is_never_picked_twice_in_a_row()
    {
        var renderer = Renderer(4);
        var previous = renderer.Pick().Name;

        for (var i = 0; i < 500; i++)
        {
            var next = renderer.Pick().Name;
            Assert.NotEqual(previous, next);
            previous = next;
        }
    }

    [Fact]
    public void Every_style_gets_picked_eventually_and_roughly_equally()
    {
        var renderer = Renderer(5);

        var counts = Enumerable.Range(0, 5000)
            .Select(_ => renderer.Pick().Name)
            .GroupBy(name => name)
            .ToDictionary(g => g.Key, g => g.Count());

        Assert.Equal(5, counts.Count);
        Assert.All(counts.Values, count => Assert.InRange(count, 800, 1200));
    }

    [Fact]
    public void The_first_pick_can_be_any_style_including_the_last_in_the_list()
    {
        var firstPicks = Enumerable.Range(0, 200)
            .Select(seed => Renderer(3, seed).Pick().Name)
            .ToHashSet();

        Assert.Equal(3, firstPicks.Count);
    }

    [Fact]
    public void Selecting_a_style_by_name_ignores_case_and_returns_only_that_style()
    {
        var selected = SlipStyles.Select("TICKET");

        Assert.Equal("ticket", Assert.Single(selected).Name);
    }

    [Fact]
    public void An_empty_style_name_selects_every_style()
    {
        Assert.Equal(SlipStyles.All().Count, SlipStyles.Select("").Count);
        Assert.Equal(SlipStyles.All().Count, SlipStyles.Select(null).Count);
    }

    [Fact]
    public void An_unknown_style_name_is_rejected_and_lists_the_choices()
    {
        var error = Assert.Throws<ArgumentException>(() => SlipStyles.Select("fancy"));

        Assert.Contains("fancy", error.Message);
        Assert.Contains("newspaper", error.Message);
    }

    [Fact]
    public void Only_seasonal_styles_are_picked_on_christmas_day()
    {
        var picked = PickedNames(Seasonal(On(12, 25)));

        Assert.Equal(["xmas0", "xmas1"], picked.Order());
    }

    [Theory]
    [InlineData(12, 24)]
    [InlineData(12, 26)]
    [InlineData(1, 25)]
    [InlineData(6, 25)]
    public void Seasonal_styles_are_never_picked_on_other_days(int month, int day)
    {
        var picked = PickedNames(Seasonal(On(month, day)));

        Assert.Equal(["plain0", "plain1"], picked.Order());
    }

    [Fact]
    public void The_date_is_checked_at_pick_time_so_a_service_running_over_midnight_follows_it()
    {
        var clock = On(12, 24, 23);
        var renderer = Seasonal(clock);

        Assert.DoesNotContain(PickedNames(renderer), n => n.StartsWith("xmas"));

        clock.Now = new DateTimeOffset(2026, 12, 25, 0, 5, 0, TimeSpan.Zero);
        Assert.All(PickedNames(renderer), n => Assert.StartsWith("xmas", n));

        clock.Now = new DateTimeOffset(2026, 12, 26, 0, 5, 0, TimeSpan.Zero);
        Assert.DoesNotContain(PickedNames(renderer), n => n.StartsWith("xmas"));
    }

    [Fact]
    public void The_same_style_is_still_never_picked_twice_in_a_row_across_the_christmas_boundary()
    {
        var clock = On(12, 24, 23);
        var renderer = Seasonal(clock);
        var previous = renderer.Pick().Name;

        for (var i = 0; i < 500; i++)
        {
            if (i == 250)
                clock.Now = new DateTimeOffset(2026, 12, 25, 1, 0, 0, TimeSpan.Zero);

            var next = renderer.Pick().Name;
            Assert.NotEqual(previous, next);
            previous = next;
        }
    }

    [Fact]
    public void A_renderer_without_seasonal_styles_ignores_christmas()
    {
        var renderer = new SlipRenderer([new NamedStyle("plain0"), new NamedStyle("plain1")], new Random(1), clock: On(12, 25));

        Assert.Equal(["plain0", "plain1"], PickedNames(renderer).Order());
    }

    [Fact]
    public void A_pinned_style_wins_over_the_seasonal_ones_on_christmas_day()
    {
        var renderer = new SlipRenderer(SlipStyles.Select("ticket"), new Random(1), clock: On(12, 25));

        Assert.All(Enumerable.Range(0, 50), _ => Assert.Equal("ticket", renderer.Pick().Name));
    }

    [Fact]
    public void A_christmas_style_can_be_pinned_by_name_on_any_day()
    {
        var selected = SlipStyles.Select("XMAS-TREE");

        Assert.Equal("xmas-tree", Assert.Single(selected).Name);
    }

    [Fact]
    public void An_empty_style_name_does_not_select_the_christmas_styles()
    {
        Assert.DoesNotContain(SlipStyles.Select(""), s => s.Name.StartsWith("xmas"));
    }

    private static SlipRenderer Holidays(FixedClock clock) =>
        new([new NamedStyle("plain0"), new NamedStyle("plain1")], new Random(1), [new NamedStyle("xmas0"), new NamedStyle("xmas1")], clock,
            [new NamedStyle("ny0"), new NamedStyle("ny1")]);

    [Theory]
    [InlineData(12, 25, "xmas")]
    [InlineData(1, 1, "ny")]
    [InlineData(12, 31, "plain")]
    [InlineData(1, 2, "plain")]
    [InlineData(2, 1, "plain")]
    public void Each_holiday_uses_only_its_own_styles(int month, int day, string prefix)
    {
        var picked = PickedNames(Holidays(On(month, day)));

        Assert.Equal([$"{prefix}0", $"{prefix}1"], picked.Order());
    }

    [Fact]
    public void A_service_running_over_new_years_eve_switches_at_midnight_and_back_the_next_day()
    {
        var clock = On(12, 31, 23);
        var renderer = Holidays(clock);

        Assert.All(PickedNames(renderer), n => Assert.StartsWith("plain", n));

        clock.Now = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        Assert.All(PickedNames(renderer), n => Assert.StartsWith("ny", n));

        clock.Now = new DateTimeOffset(2027, 1, 2, 0, 0, 0, TimeSpan.Zero);
        Assert.All(PickedNames(renderer), n => Assert.StartsWith("plain", n));
    }

    [Fact]
    public void A_new_year_style_can_be_pinned_by_name_on_any_day()
    {
        Assert.Equal("newyear-toast", Assert.Single(SlipStyles.Select("NEWYEAR-TOAST")).Name);
        Assert.DoesNotContain(SlipStyles.Select(""), s => s.Name.StartsWith("newyear"));
    }

    private static LayoutSlips Themed(Func<bool> active) =>
        new(active, [new NamedStyle("aloft0"), new NamedStyle("aloft1")], [new NamedStyle("santa0"), new NamedStyle("santa1")], [new NamedStyle("party0"), new NamedStyle("party1")]);

    private static SlipRenderer WithLayout(FixedClock clock, Func<bool> active) =>
        new([new NamedStyle("plain0"), new NamedStyle("plain1")], new Random(1), [new NamedStyle("xmas0"), new NamedStyle("xmas1")], clock,
            [new NamedStyle("ny0"), new NamedStyle("ny1")], Themed(active));

    [Theory]
    [InlineData(6, 1, "aloft", "plain")]
    [InlineData(12, 25, "santa", "xmas")]
    [InlineData(1, 1, "party", "ny")]
    public void A_layout_with_its_own_slips_replaces_the_others_only_while_it_is_chosen(int month, int day, string chosen, string otherwise)
    {
        var active = false;
        var renderer = WithLayout(On(month, day), () => active);
        Assert.Equal([$"{otherwise}0", $"{otherwise}1"], PickedNames(renderer).Order());

        active = true;
        Assert.Equal([$"{chosen}0", $"{chosen}1"], PickedNames(renderer).Order());

        active = false;
        Assert.Equal([$"{otherwise}0", $"{otherwise}1"], PickedNames(renderer).Order());
    }

    [Fact]
    public void A_layout_without_holiday_slips_prints_its_everyday_ones_on_christmas_day()
    {
        var slips = Themed(() => true) with { Christmas = [], NewYear = [] };
        var renderer = new SlipRenderer([new NamedStyle("plain0")], new Random(1), [new NamedStyle("xmas0")], On(12, 25), layoutSlips: slips);

        Assert.Equal(["aloft0", "aloft1"], PickedNames(renderer).Order());
    }
}
