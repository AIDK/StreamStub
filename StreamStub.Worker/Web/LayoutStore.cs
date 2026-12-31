namespace StreamStub.Worker.Web;

// Remembers what the dashboard says about slips: which layout was chosen last, and whether the Aloft layout prints its
// own slips. So printing follows both with no browser open and after a restart.
// The browser keeps its own copy of the layout for drawing the page; the one here is only for printing.
public sealed class LayoutStore
{
    public const string FileName = "layout.txt";
    public const string AloftSlipsFileName = "aloft-slips.txt";

    private const string AloftLayout = "aloft";
    private const string On = "on";
    private const string Off = "off";
    private const int MaxLength = 40;

    private readonly string _folder;
    private readonly ILogger _logger;
    private readonly Lock _gate = new();
    private volatile string? _current;
    private volatile bool _aloftSlips;

    public LayoutStore(string folder, ILogger<LayoutStore> logger)
    {
        _folder = folder;
        _logger = logger;
        _current = Read(FileName) is { } saved && IsValid(saved) ? saved : null;

        // On unless it was turned off.
        _aloftSlips = Read(AloftSlipsFileName) != Off;
    }

    // Null until a layout has been chosen on the page.
    public string? Current => _current;

    // The switch on the page. It only matters while the Aloft layout is chosen.
    public bool AloftSlips => _aloftSlips;

    public bool PrintsAloftSlips => _current == AloftLayout && _aloftSlips;

    // False when the id cannot be a layout. The choice counts at once, even if it cannot be saved for the next start.
    public bool Choose(string layout)
    {
        if (!IsValid(layout))
            return false;

        lock (_gate)
        {
            if (layout != _current)
            {
                _current = layout;
                Save(FileName, layout);
            }
        }

        return true;
    }

    // Like Choose, this counts at once.
    public void SetAloftSlips(bool on)
    {
        lock (_gate)
        {
            if (on != _aloftSlips)
            {
                _aloftSlips = on;
                Save(AloftSlipsFileName, on ? On : Off);
            }
        }
    }

    private string? Read(string name)
    {
        var file = Path.Combine(_folder, name);
        try
        {
            return File.Exists(file) ? File.ReadAllText(file).Trim() : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not read the dashboard setting in {Path}", file);
            return null;
        }
    }

    private void Save(string name, string value)
    {
        var file = Path.Combine(_folder, name);
        try
        {
            Directory.CreateDirectory(_folder);
            var temp = file + ".tmp";
            File.WriteAllText(temp, value);
            File.Move(temp, file, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not save the dashboard setting to {Path}", file);
        }
    }

    // The page owns the list of layouts, so only the form of the id is checked.
    private static bool IsValid(string layout) =>
        layout.Length is > 0 and <= MaxLength && layout.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');
}
