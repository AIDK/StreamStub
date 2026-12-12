using SkiaSharp;

namespace StreamStub.Worker.Printing;

// Turns a slip bitmap into ESC/POS bytes: initialise, raster image in strips, feed, partial cut.
public sealed class EscPosEncoder(int threshold = 128, int feedLines = 3)
{
    // Cheap printers can choke on one huge raster command, so the image goes out in bands.
    private const int StripHeight = 128;

    private const byte Esc = 0x1B;
    private const byte Gs = 0x1D;

    public byte[] Encode(SKBitmap bitmap)
    {
        if (bitmap.Width == 0 || bitmap.Height == 0)
            throw new ArgumentException("The bitmap is empty.", nameof(bitmap));

        var bytesPerRow = (bitmap.Width + 7) / 8;
        var pixels = bitmap.Pixels;
        var output = new List<byte>();

        // ESC @ : reset the printer to its defaults
        output.AddRange([Esc, 0x40]);

        for (var top = 0; top < bitmap.Height; top += StripHeight)
        {
            var rows = Math.Min(StripHeight, bitmap.Height - top);

            // GS v 0 m xL xH yL yH : print raster bit image, m = 0 (normal density)
            output.AddRange([Gs, 0x76, 0x30, 0x00, Low(bytesPerRow), High(bytesPerRow), Low(rows), High(rows)]);

            for (var y = top; y < top + rows; y++)
                AddRow(output, pixels, bitmap.Width, y, bytesPerRow);
        }

        // ESC d n : print and feed n lines, clearing the cutter
        output.AddRange([Esc, 0x64, (byte)feedLines]);

        // GS V 66 0 : feed to the cut position, then partial cut
        output.AddRange([Gs, 0x56, 0x42, 0x00]);

        return [.. output];
    }

    // One bit per pixel, leftmost pixel in the most significant bit, 1 = black. Padding bits stay white.
    private void AddRow(List<byte> output, SKColor[] pixels, int width, int y, int bytesPerRow)
    {
        for (var b = 0; b < bytesPerRow; b++)
        {
            var value = 0;
            for (var bit = 0; bit < 8; bit++)
            {
                var x = b * 8 + bit;
                if (x < width && IsBlack(pixels[y * width + x]))
                    value |= 0x80 >> bit;
            }

            output.Add((byte)value);
        }
    }

    // Transparent pixels count as white paper.
    private bool IsBlack(SKColor color)
    {
        var luma = (299 * color.Red + 587 * color.Green + 114 * color.Blue) / 1000;
        var onWhite = (luma * color.Alpha + 255 * (255 - color.Alpha)) / 255;
        return onWhite < threshold;
    }

    private static byte Low(int value) => (byte)(value & 0xFF);

    private static byte High(int value) => (byte)((value >> 8) & 0xFF);
}
