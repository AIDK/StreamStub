namespace StreamStub.Worker.Printing;

public enum PrinterMode
{
    None,
    File,
    Spooler
}

public sealed class PrinterOptions
{
    public const string SectionName = "Printer";

    public PrinterMode Mode { get; set; } = PrinterMode.None;

    // Spooler mode: the printer's name as Windows shows it.
    public string PrinterName { get; set; } = "";

    // File mode: where the .bin files go. Empty means %LOCALAPPDATA%\StreamStub\slips.
    public string OutputDirectory { get; set; } = "";
}
