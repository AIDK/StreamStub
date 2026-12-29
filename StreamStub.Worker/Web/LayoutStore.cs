namespace StreamStub.Worker.Web;

// Remembers which dashboard layout was chosen last, so slips can match it with no browser open and after a restart.
// The browser keeps its own copy for drawing the page; this one is only for printing.
public sealed class LayoutStore
{
    public const string FileName = "layout.txt";

    private const int MaxLength = 40;

    private readonly string _file;
    private readonly ILogger _logger;
    private readonly Lock _gate = new();
    private volatile string? _current;

    public LayoutStore(string folder, ILogger<LayoutStore> logger)
    {
        _file = Path.Combine(folder, FileName);
        _logger = logger;

        try
        {
            if (File.Exists(_file) && File.ReadAllText(_file).Trim() is var saved && IsValid(saved))
                _current = saved;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not read the chosen dashboard layout from {Path}", _file);
        }
    }

    // Null until a layout has been chosen on the page.
    public string? Current => _current;

    // False when the id cannot be a layout. The choice counts at once, even if it cannot be saved for the next start.
    public bool Choose(string layout)
    {
        if (!IsValid(layout))
            return false;

        lock (_gate)
        {
            if (layout == _current)
                return true;

            _current = layout;

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
                var temp = _file + ".tmp";
                File.WriteAllText(temp, layout);
                File.Move(temp, _file, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Could not save the chosen dashboard layout to {Path}", _file);
            }
        }

        return true;
    }

    // The page owns the list of layouts, so only the form of the id is checked.
    private static bool IsValid(string layout) =>
        layout.Length is > 0 and <= MaxLength && layout.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');
}
