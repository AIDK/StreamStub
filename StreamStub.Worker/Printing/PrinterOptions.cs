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

    // Where a PNG of each slip is saved. Empty means the output directory in File mode and no previews otherwise.
    public string PreviewDirectory { get; set; } = "";

    // A slip style name (newspaper, ticket, receipt, boardingpass, fortune, or xmas-tree, xmas-card, xmas-gift) to always use. Empty picks a random one each time.
    public string Style { get; set; } = "";

    // Mix the Christmas styles into the random pick on 25 December. Has no effect when a style is pinned.
    public bool Seasonal { get; set; } = true;
}
