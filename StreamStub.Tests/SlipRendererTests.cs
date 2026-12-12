using SkiaSharp;
using StreamStub.Worker.Printing;

namespace StreamStub.Tests;

public class SlipRendererTests
{
    private static readonly DateTimeOffset Started = new(2026, 3, 14, 18, 30, 0, TimeSpan.Zero);

    private static Slip SampleSlip(string name = "Some Streamer", string game = "Elden Ring") =>
        new(name, Started, "https://twitch.tv/some_streamer", game);

    private static SlipRenderer Renderer() => new(TimeZoneInfo.Utc);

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
    public void The_slip_is_exactly_the_printable_width()
    {
        using var bitmap = Renderer().Render(SampleSlip());

        Assert.Equal(SlipRenderer.Width, bitmap.Width);
    }

    [Fact]
    public void The_slip_is_cropped_to_its_content()
    {
        using var bitmap = Renderer().Render(SampleSlip());

        Assert.InRange(bitmap.Height, 400, 1399);
    }

    [Fact]
    public void The_slip_has_a_white_background_with_dark_content()
    {
        using var bitmap = Renderer().Render(SampleSlip());

        Assert.Equal(SKColors.White, bitmap.GetPixel(0, 0));
        Assert.True(DarkPixels(bitmap, 0, 0, bitmap.Width, bitmap.Height) > 1000);
    }

    [Fact]
    public void The_qr_code_is_drawn_in_the_right_hand_column()
    {
        using var bitmap = Renderer().Render(SampleSlip());

        var rightColumnDark = DarkPixels(bitmap, 340, bitmap.Height / 2, bitmap.Width - 22, bitmap.Height - 100);
        Assert.True(rightColumnDark > 5000);
    }

    [Fact]
    public void A_missing_game_still_renders_a_complete_slip()
    {
        using var withGame = Renderer().Render(SampleSlip());
        using var withoutGame = Renderer().Render(SampleSlip(game: ""));

        Assert.Equal(SlipRenderer.Width, withoutGame.Width);
        Assert.True(DarkPixels(withoutGame, 0, 0, withoutGame.Width, withoutGame.Height) > 1000);
        Assert.NotEqual(
            DarkPixels(withGame, 0, 0, withGame.Width, withGame.Height),
            DarkPixels(withoutGame, 0, 0, withoutGame.Width, withoutGame.Height));
    }

    [Fact]
    public void The_longest_twitch_display_name_still_renders_within_the_width()
    {
        using var bitmap = Renderer().Render(SampleSlip(new string('W', 25)));

        Assert.Equal(SlipRenderer.Width, bitmap.Width);
        AssertSideMarginsAreClear(bitmap);
    }

    [Fact]
    public void Different_japanese_names_draw_different_glyphs_not_identical_empty_boxes()
    {
        // Needs an installed font with Japanese glyphs, as Windows has.
        if (SKFontManager.Default.MatchCharacter('ゆ') is null)
            return;

        using var first = Renderer().Render(SampleSlip("ゆうた"));
        using var second = Renderer().Render(SampleSlip("あいう"));

        Assert.False(first.Bytes.SequenceEqual(second.Bytes));
    }

    [Fact]
    public void A_name_no_font_can_draw_falls_back_to_the_login()
    {
        // Private-use code points have no glyphs in any installed font.
        using var unprintable = Renderer().Render(SampleSlip(""));
        using var login = Renderer().Render(SampleSlip("some_streamer"));

        Assert.True(unprintable.Bytes.SequenceEqual(login.Bytes));
    }

    [Fact]
    public void A_game_no_font_can_draw_is_left_out()
    {
        using var unprintable = Renderer().Render(SampleSlip(game: ""));
        using var none = Renderer().Render(SampleSlip(game: ""));

        Assert.True(unprintable.Bytes.SequenceEqual(none.Bytes));
    }

    [Fact]
    public void A_long_game_name_does_not_overflow_the_margins()
    {
        using var bitmap = Renderer().Render(SampleSlip(game: "The Legend of Zelda: Tears of the Kingdom Collector's Edition"));

        AssertSideMarginsAreClear(bitmap);
    }
}
