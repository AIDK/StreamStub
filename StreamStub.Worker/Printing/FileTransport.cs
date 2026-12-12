namespace StreamStub.Worker.Printing;

// Writes each slip's raw bytes to its own .bin file, for testing without a printer.
public sealed class FileTransport(string directory) : IPrinterTransport
{
    public async Task WriteAsync(byte[] data, CancellationToken ct)
    {
        Directory.CreateDirectory(directory);

        var unique = Guid.NewGuid().ToString("N")[..6];
        var path = Path.Combine(directory, $"slip-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{unique}.bin");

        await File.WriteAllBytesAsync(path, data, ct);
    }
}
