using System.Globalization;
using SkiaSharp;

namespace StreamStub.Worker.Printing;

// One look for the slip. The renderer picks a style for each announcement.
public interface ISlipStyle
{
    // Short lowercase name, used in logs, preview file names and the Printer:Style setting.
    string Name { get; }

    SKBitmap Render(Slip slip);
}

// What every style shows: the streamer, the game, when they went live and where to watch.
internal sealed record SlipDetails(string Name, string Game, DateTimeOffset Start, string Url)
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    // The link without its scheme, as printed on slips that show it as text.
    public string ShortUrl => Url.StartsWith("https://", StringComparison.Ordinal) ? Url[8..] : Url;

    public bool HasGame => !string.IsNullOrWhiteSpace(Game);
    public string Time => Start.ToString("HH:mm", Culture);
    public string Weekday => Start.ToString("dddd", Culture);
    public string LongDate => Start.ToString("ddd d MMMM yyyy", Culture);
    public string DayAndMonth => Start.ToString("ddd d MMM", Culture);
    public string ShortDate => Start.ToString("ddd d MMM yyyy", Culture);
}

// Sets up the canvas, the fonts and the font fallback, then lets the style draw and crops to the content.
public abstract class SlipStyle(TimeZoneInfo? timeZone) : ISlipStyle
{
    private const int MaxHeight = 1400;
    protected const int BottomPadding = 40;

    private readonly TimeZoneInfo _timeZone = timeZone ?? TimeZoneInfo.Local;

    public abstract string Name { get; }

    public SKBitmap Render(Slip slip)
    {
        var start = TimeZoneInfo.ConvertTime(slip.StartedAt, _timeZone);

        using var tall = new SKBitmap(SlipRenderer.Width, MaxHeight);
        using var canvas = new SKCanvas(tall);
        canvas.Clear(SKColors.White);
        using var fonts = new SlipFonts();

        // A name no installed font can draw would print as empty boxes, so show the login instead.
        var name = fonts.CanDraw(slip.StreamerName) ? slip.StreamerName : slip.Login;
        var game = fonts.CanDraw(slip.GameName) ? slip.GameName : "";

        var height = Draw(canvas, fonts, new SlipDetails(name, game, start, slip.Url));
        return SlipDraw.Crop(tall, Math.Min(MaxHeight, (int)MathF.Ceiling(height)));
    }

    // Draws onto a white canvas 576 pixels wide and returns the y where the slip ends.
    internal abstract float Draw(SKCanvas canvas, SlipFonts fonts, SlipDetails slip);
}
