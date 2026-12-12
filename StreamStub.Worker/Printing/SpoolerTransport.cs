using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace StreamStub.Worker.Printing;

// Sends raw bytes to a Windows printer through the print spooler, bypassing the driver's own formatting.
[SupportedOSPlatform("windows")]
public sealed class SpoolerTransport : IPrinterTransport
{
    private readonly string _printerName;

    public SpoolerTransport(string printerName)
    {
        if (string.IsNullOrWhiteSpace(printerName))
            throw new ArgumentException("A printer name is required.", nameof(printerName));

        _printerName = printerName;
    }

    // WritePrinter blocks until the spooler has taken the data.
    public Task WriteAsync(byte[] data, CancellationToken ct) => Task.Run(() => Send(data), ct);

    private void Send(byte[] data)
    {
        if (!OpenPrinter(_printerName, out var printer, IntPtr.Zero))
            throw Failure($"Could not open printer '{_printerName}'");

        try
        {
            var doc = new DocInfo { DocName = "StreamStub slip", OutputFile = null, DataType = "RAW" };
            if (StartDocPrinter(printer, 1, ref doc) == 0)
                throw Failure("Could not start the print job");

            try
            {
                if (!StartPagePrinter(printer))
                    throw Failure("Could not start the print page");

                try
                {
                    if (!WritePrinter(printer, data, data.Length, out var written))
                        throw Failure("Could not write to the printer");

                    if (written != data.Length)
                        throw new IOException($"The spooler accepted {written} of {data.Length} bytes.");
                }
                finally
                {
                    EndPagePrinter(printer);
                }
            }
            finally
            {
                EndDocPrinter(printer);
            }
        }
        finally
        {
            ClosePrinter(printer);
        }
    }

    private static Win32Exception Failure(string message) => new(Marshal.GetLastWin32Error(), message);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DocInfo
    {
        public string DocName;
        public string? OutputFile;
        public string DataType;
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool OpenPrinter(string printerName, out IntPtr printer, IntPtr defaults);

    [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int StartDocPrinter(IntPtr printer, int level, ref DocInfo doc);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool StartPagePrinter(IntPtr printer);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool WritePrinter(IntPtr printer, byte[] buffer, int count, out int written);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndPagePrinter(IntPtr printer);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndDocPrinter(IntPtr printer);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr printer);
}
