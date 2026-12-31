using SkiaSharp;
using StreamStub.Worker.Printing;

namespace StreamStub.Tests;

public class AloftStyleTests
{
    private static readonly DateTimeOffset Started = new(2026, 3, 14, 18, 30, 0, TimeSpan.Zero);

    private static Slip SampleSlip(string name = "Some Streamer", string game = "Elden Ring", string login = "some_streamer") =>
        new(name, Started, $"https://twitch.tv/{login}", game);

    private static ISlipStyle Style(string name) => SlipStyles.Select(name, TimeZoneInfo.Utc).Single();

    public static TheoryData<string> Names() => new(Enum.GetValues<AloftHat>().SelectMany(hat => SlipStyles.Aloft(hat: hat)).Select(s => s.Name));

    [Fact]
    public void There_are_fourteen_styles_and_a_hat_adds_the_holiday_to_the_name()
    {
        string[] names = ["aloft-islands", "aloft-storybook", "aloft-chart", "aloft-nightfall", "aloft-wanderer", "aloft-balloon", "aloft-whale", "aloft-lighthouse", "aloft-bottle",
            "aloft-cuckoo", "aloft-angler", "aloft-ship", "aloft-notice", "aloft-express"];

        Assert.Equal(names, SlipStyles.Aloft().Select(s => s.Name));
        Assert.Equal(names.Select(n => n + "-xmas"), SlipStyles.Aloft(hat: AloftHat.Santa).Select(s => s.Name));
        Assert.Equal(names.Select(n => n + "-newyear"), SlipStyles.Aloft(hat: AloftHat.Party).Select(s => s.Name));
    }

    [Fact]
    public void They_are_not_among_the_styles_picked_for_other_layouts()
    {
        Assert.DoesNotContain(SlipStyles.Select(""), s => s.Name.StartsWith("aloft"));
    }

    // These pictures run to the paper's edge, so instead of clear margins: whatever the text, the edges look the same.
    [Theory]
    [MemberData(nameof(Names))]
    public void Long_text_never_reaches_the_edges(string style)
    {
        // Same login, so the same wanderer and ground.
        using var usual = Style(style).Render(SampleSlip());

        foreach (var slip in new[]
        {
            SampleSlip(new string('W', 25)),
            SampleSlip(game: new string('x', 80)),
            SampleSlip(game: "The Legend of Zelda: Tears of the Kingdom Collector's Edition"),
        })
        {
            using var bitmap = Style(style).Render(slip);

            // Above y 600 is the picture (the sideways train is all picture).
            // Below it the only ink allowed at the edges is a frame, which is the same on every row.
            var picture = style.StartsWith("aloft-express") ? usual.Height : 600;
            for (var y = 0; y < picture; y++)
                AssertEdgesEqual(usual, y, bitmap, y);

            var belowPicture = PictureBottom(style);
            for (var y = belowPicture; y < Math.Min(usual.Height, bitmap.Height) - 120; y++)
                AssertEdgesEqual(usual, belowPicture, bitmap, y);
        }

        static void AssertEdgesEqual(SKBitmap expected, int expectedY, SKBitmap actual, int y)
        {
            for (var x = 0; x < 8; x++)
            {
                Assert.Equal(expected.GetPixel(x, expectedY), actual.GetPixel(x, y));
                Assert.Equal(expected.GetPixel(expected.Width - 1 - x, expectedY), actual.GetPixel(actual.Width - 1 - x, y));
            }
        }
    }

    // Below this row a style has only text, a QR code and perhaps a frame.
    private static int PictureBottom(string style) => style switch
    {
        _ when style.StartsWith("aloft-lighthouse") => 1060,
        _ when style.StartsWith("aloft-bottle") => 850,
        _ when style.StartsWith("aloft-cuckoo") => 1020,
        _ when style.StartsWith("aloft-angler") => 1060,
        _ when style.StartsWith("aloft-ship") => 890,

        // The notice's board and strips move down with the text, and the train has no text below it.
        _ when style.StartsWith("aloft-notice") || style.StartsWith("aloft-express") => int.MaxValue,
        _ => 740
    };

    [Theory]
    [InlineData(3, 320, 256)]
    [InlineData(21, 256, 320)]
    public void The_cuckoo_clock_shows_the_time_the_stream_started(int hour, int onHand, int offHand)
    {
        var started = new DateTimeOffset(2026, 3, 14, hour, 0, 0, TimeSpan.Zero);
        using var bitmap = new AloftCuckooStyle(TimeZoneInfo.Utc).Render(SampleSlip() with { StartedAt = started });

        Assert.Equal(SKColors.Black, bitmap.GetPixel(onHand, 470));
        Assert.Equal(SKColors.White, bitmap.GetPixel(offHand, 470));
    }

    // Expected values were worked out with hash() from wwwroot/index.html and the order of GUYS in aloft-art.js.
    [Theory]
    [InlineData("voxelviv", "The Raincoat Frog")]
    [InlineData("hexherb", "The Fox Courier")]
    [InlineData("kiteandkeel", "The Walking Kettle")]
    [InlineData("lantern", "The Mushroom")]
    [InlineData("mossyknuckles", "The Owl Scholar")]
    [InlineData("brontobean", "The Bucket Knight")]
    [InlineData("ninanoclip", "The Star Cat")]
    [InlineData("pixelwren", "The Lantern Ghost")]
    [InlineData("tinafromtuesday", "The Cactus Gardener")]
    [InlineData("ottersignal", "The Penguin Postie")]
    [InlineData("gravelbeard", "The Deep Diver")]
    [InlineData("baker5", "The Hedgehog Baker")]
    public void A_streamer_is_the_same_wanderer_as_on_the_dashboard(string login, string title)
    {
        Assert.Equal(title, AloftArt.TitleOf(AloftArt.WandererFor(login)));
    }

    [Fact]
    public void All_twelve_wanderers_can_be_drawn_in_every_hat()
    {
        // One login for each wanderer.
        var logins = Enumerable.Range(0, 200).Select(i => $"login{i}").DistinctBy(AloftArt.WandererFor).ToList();
        Assert.Equal(12, logins.Count);

        foreach (var login in logins)
        {
            var renders = Enum.GetValues<AloftHat>().Select(hat => new AloftIslandsStyle(TimeZoneInfo.Utc, hat).Render(SampleSlip(login: login))).ToList();
            Assert.Equal(3, renders.Select(r => Convert.ToHexString(r.Bytes)).Distinct().Count());
            renders.ForEach(r => r.Dispose());
        }
    }
}
