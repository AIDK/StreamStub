using SkiaSharp;
using StreamStub.Worker.Printing;

namespace StreamStub.Tests;

public class EscPosEncoderTests
{
    // ESC @, then the tail: ESC d 3 (feed three lines) and GS V 66 0 (partial cut).
    private static readonly byte[] Init = [0x1B, 0x40];
    private static readonly byte[] Tail = [0x1B, 0x64, 0x03, 0x1D, 0x56, 0x42, 0x00];

    private static SKBitmap WhiteBitmap(int width, int height)
    {
        var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.White);
        return bitmap;
    }

    private static byte[] Encode(SKBitmap bitmap) => new EscPosEncoder().Encode(bitmap);

    private static byte[] Concat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    [Fact]
    public void An_all_white_bitmap_encodes_to_the_exact_command_sequence()
    {
        using var bitmap = WhiteBitmap(8, 2);

        var bytes = Encode(bitmap);

        // GS v 0 m=0, 1 byte per row (xL=1, xH=0), 2 rows (yL=2, yH=0), then two white rows.
        byte[] raster = [0x1D, 0x76, 0x30, 0x00, 0x01, 0x00, 0x02, 0x00, 0x00, 0x00];
        Assert.Equal(Concat(Init, raster, Tail), bytes);
    }

    [Fact]
    public void The_leftmost_pixel_is_the_most_significant_bit()
    {
        using var bitmap = WhiteBitmap(8, 1);
        bitmap.SetPixel(0, 0, SKColors.Black);
        bitmap.SetPixel(7, 0, SKColors.Black);

        var bytes = Encode(bitmap);

        // 1000 0001
        Assert.Equal(0x81, bytes[Init.Length + 8]);
    }

    [Fact]
    public void Pixels_are_packed_eight_to_a_byte_across_the_row()
    {
        using var bitmap = WhiteBitmap(16, 1);
        bitmap.SetPixel(1, 0, SKColors.Black);
        bitmap.SetPixel(2, 0, SKColors.Black);
        bitmap.SetPixel(8, 0, SKColors.Black);

        var bytes = Encode(bitmap);

        // byte 0 = 0110 0000, byte 1 = 1000 0000
        Assert.Equal(new byte[] { 0x60, 0x80 }, bytes.Skip(Init.Length + 8).Take(2));
    }

    [Fact]
    public void A_width_that_is_not_a_multiple_of_eight_is_padded_with_white()
    {
        using var bitmap = new SKBitmap(10, 1);
        bitmap.Erase(SKColors.Black);

        var bytes = Encode(bitmap);

        // 2 bytes per row; the 10 black pixels fill byte 0 and the top two bits of byte 1.
        Assert.Equal(0x02, bytes[Init.Length + 4]);
        Assert.Equal(new byte[] { 0xFF, 0xC0 }, bytes.Skip(Init.Length + 8).Take(2));
    }

    [Fact]
    public void A_tall_image_is_split_into_strips_of_128_rows()
    {
        using var bitmap = WhiteBitmap(8, 300);

        var bytes = Encode(bitmap);

        // 128 + 128 + 44 rows, one byte per row.
        byte[] strip1 = [0x1D, 0x76, 0x30, 0x00, 0x01, 0x00, 0x80, 0x00];
        byte[] strip3 = [0x1D, 0x76, 0x30, 0x00, 0x01, 0x00, 0x2C, 0x00];
        var second = Init.Length + 8 + 128;
        var third = second + 8 + 128;

        Assert.Equal(strip1, bytes.Skip(Init.Length).Take(8));
        Assert.Equal(strip1, bytes.Skip(second).Take(8));
        Assert.Equal(strip3, bytes.Skip(third).Take(8));
        Assert.Equal(third + 8 + 44 + Tail.Length, bytes.Length);
    }

    [Fact]
    public void A_dark_grey_prints_black_and_a_light_grey_prints_white()
    {
        using var bitmap = WhiteBitmap(8, 1);
        bitmap.SetPixel(0, 0, new SKColor(100, 100, 100));
        bitmap.SetPixel(1, 0, new SKColor(200, 200, 200));

        var bytes = Encode(bitmap);

        // 1000 0000
        Assert.Equal(0x80, bytes[Init.Length + 8]);
    }

    [Fact]
    public void Transparent_pixels_count_as_white_paper()
    {
        using var bitmap = new SKBitmap(8, 1);
        bitmap.Erase(SKColors.Transparent);

        var bytes = Encode(bitmap);

        Assert.Equal(0x00, bytes[Init.Length + 8]);
    }

    [Fact]
    public void An_empty_bitmap_is_rejected()
    {
        using var bitmap = new SKBitmap();

        Assert.Throws<ArgumentException>(() => Encode(bitmap));
    }

    [Fact]
    public void A_rendered_slip_encodes_to_576_dots_wide_and_the_expected_length()
    {
        var slip = new Slip("Some Streamer", new DateTimeOffset(2026, 3, 14, 18, 30, 0, TimeSpan.Zero), "https://twitch.tv/some_streamer", "Elden Ring");
        using var bitmap = new NewspaperStyle(TimeZoneInfo.Utc).Render(slip);

        var bytes = Encode(bitmap);

        // 576 dots = 72 bytes per row, so xL = 72 and xH = 0 in every strip header.
        Assert.Equal(72, bytes[Init.Length + 4]);
        Assert.Equal(0, bytes[Init.Length + 5]);

        var strips = (bitmap.Height + 127) / 128;
        Assert.Equal(Init.Length + strips * 8 + bitmap.Height * 72 + Tail.Length, bytes.Length);
    }
}
