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
}
