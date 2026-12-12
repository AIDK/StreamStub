using SkiaSharp;
using StreamStub.Worker.Printing;

namespace StreamStub.Tests;

public class SlipRendererTests
{
    private static readonly DateTimeOffset Started = new(2026, 3, 14, 18, 30, 0, TimeSpan.Zero);

    private static Slip SampleSlip(string name = "Some Streamer") =>
        new(name, Started, "https://twitch.tv/some_streamer");

    private static SlipRenderer Renderer() => new(TimeZoneInfo.Utc);

    private static int DarkPixels(SKBitmap bitmap, int top, int bottom)
    {
        var count = 0;
        for (var y = top; y < bottom; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).Red < 128)
                    count++;
            }
        }

        return count;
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

        Assert.InRange(bitmap.Height, 300, 1199);
    }

    [Fact]
    public void The_slip_has_a_white_background_with_dark_content()
    {
        using var bitmap = Renderer().Render(SampleSlip());

        Assert.Equal(SKColors.White, bitmap.GetPixel(0, 0));
        Assert.True(DarkPixels(bitmap, 0, bitmap.Height) > 1000);
    }

    [Fact]
    public void The_qr_code_is_drawn_in_the_lower_half()
    {
        using var bitmap = Renderer().Render(SampleSlip());

        var lowerHalfDark = DarkPixels(bitmap, bitmap.Height / 2 - 60, bitmap.Height - 100);
        Assert.True(lowerHalfDark > 5000);
    }

    [Fact]
    public void The_longest_twitch_display_name_still_renders_within_the_width()
    {
        using var bitmap = Renderer().Render(SampleSlip(new string('W', 25)));

        Assert.Equal(SlipRenderer.Width, bitmap.Width);
        // Margins stay clear: nothing dark in the outer 8 pixels on either side.
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < 8; x++)
            {
                Assert.True(bitmap.GetPixel(x, y).Red >= 128);
                Assert.True(bitmap.GetPixel(bitmap.Width - 1 - x, y).Red >= 128);
            }
        }
    }
}
