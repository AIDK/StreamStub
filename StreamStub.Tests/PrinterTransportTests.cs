using System.ComponentModel;
using System.Runtime.Versioning;
using StreamStub.Worker.Printing;

namespace StreamStub.Tests;

public class PrinterTransportTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "streamstub-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task The_file_transport_writes_the_exact_bytes()
    {
        byte[] data = [0x1B, 0x40, 0x00, 0xFF, 0x80];

        await new FileTransport(_directory).WriteAsync(data, CancellationToken.None);

        var file = Assert.Single(Directory.GetFiles(_directory, "slip-*.bin"));
        Assert.Equal(data, await File.ReadAllBytesAsync(file));
    }

    [Fact]
    public async Task The_file_transport_creates_the_directory_when_it_is_missing()
    {
        Assert.False(Directory.Exists(_directory));

        await new FileTransport(_directory).WriteAsync([1], CancellationToken.None);

        Assert.True(Directory.Exists(_directory));
    }

    [Fact]
    public async Task Every_slip_gets_its_own_file()
    {
        var transport = new FileTransport(_directory);

        await transport.WriteAsync([1], CancellationToken.None);
        await transport.WriteAsync([2], CancellationToken.None);
        await transport.WriteAsync([3], CancellationToken.None);

        Assert.Equal(3, Directory.GetFiles(_directory, "slip-*.bin").Length);
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void The_spooler_transport_requires_a_printer_name()
    {
        if (!OperatingSystem.IsWindows())
            return;

        Assert.Throws<ArgumentException>(() => new SpoolerTransport(" "));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public async Task The_spooler_transport_fails_clearly_for_an_unknown_printer()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var transport = new SpoolerTransport("StreamStub test printer that does not exist");

        var ex = await Assert.ThrowsAsync<Win32Exception>(() => transport.WriteAsync([1], CancellationToken.None));
        Assert.Contains("Could not open printer", ex.Message);
    }
}
