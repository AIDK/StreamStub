using System.Reflection;
using SkiaSharp;
using static StreamStub.Worker.Printing.AloftDraw;
using static StreamStub.Worker.Printing.SlipDraw;

namespace StreamStub.Worker.Printing;

// Shared by the slips that match the Aloft dashboard layout. The hat makes the holiday version of a style.
public abstract class AloftStyle(string name, TimeZoneInfo? timeZone, AloftHat hat) : SlipStyle(timeZone)
{
    protected const float Width = SlipRenderer.Width;
    protected const float Middle = Width / 2;

    // The dashboard's lettering. It is built in because Windows does not have it.
    private protected static readonly SKTypeface Title = Load("Almendra-Bold");
    private protected static readonly SKTypeface Italic = Load("Almendra-BoldItalic");
    private protected static readonly SKTypeface Book = Load("Almendra-Regular");
    private protected static readonly SKTypeface Sans = Load("AlegreyaSans-Bold");

    public override string Name { get; } = $"aloft-{name}" + hat switch
    {
        AloftHat.Santa => "-xmas",
        AloftHat.Party => "-newyear",
        _ => ""
    };

    private protected AloftHat Hat => hat;

    // Some scenes draw the wanderer smaller when a hat has to fit in too.
    private protected float Fit(float bare, float hatted) => hat == AloftHat.None ? bare : hatted;

    private static SKTypeface Load(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Fonts.{name}.ttf")
            ?? throw new InvalidOperationException($"The font {name} is not built in.");
        return SKTypeface.FromStream(stream);
    }

    private protected static int WandererOf(SlipDetails slip) => AloftArt.WandererFor(Login(slip));

    // Each streamer keeps the same ground, as on the dashboard.
    private protected static int SeedOf(SlipDetails slip) => (int)(AloftArt.Hash(Login(slip)) % 233280);

    private protected static Ground GroundOf(SlipDetails slip) => (SeedOf(slip) % 5) switch
    {
        0 or 3 => Ground.Grass,
        2 => Ground.Plank,
        _ => Ground.Cobble
    };

    private static string Login(SlipDetails slip) => slip.Url[(slip.Url.LastIndexOf('/') + 1)..];

    // Text in one of the faces above, or in an installed font when the face lacks a character.
    private protected static float Say(SKCanvas canvas, SlipFonts fonts, string text, SKTypeface face, float size, float x, float top, SKTextAlign align, float maxWidth = 0, bool inverse = false)
    {
        var usable = fonts.For(face, text);

        // The regular face has hairlines that a thermal head drops, so it is struck twice, one dot apart.
        if (usable == Book)
            Text(canvas, text, usable, size, x + 1, top, align, maxWidth, inverse);

        return Text(canvas, text, usable, size, x, top, align, maxWidth, inverse);
    }

    // The largest size up to size at which the text fits on one line.
    private protected static float SizeFor(SKTypeface face, string text, float size, float smallest, float maxWidth)
    {
        while (size > smallest && MeasureText(face, size, text) > maxWidth)
            size -= 2;

        return size;
    }

    // One line of text centred on (x, middle).
    private protected static void SayCentred(SKCanvas canvas, SlipFonts fonts, string text, SKTypeface face, float size, float smallest, float x, float middle, float maxWidth, bool inverse = false)
    {
        var usable = fonts.For(face, text);
        size = SizeFor(usable, text, size, smallest, maxWidth);
        using var font = new SKFont(usable, size);
        Text(canvas, text, usable, size, x, middle - (font.Metrics.Descent - font.Metrics.Ascent) / 2, SKTextAlign.Center, maxWidth, inverse);
    }

    private protected static void Flourish(SKCanvas canvas, float y)
    {
        const float reach = 150;
        Star(canvas, Middle, y, 13, Tone.Black);
        Line(canvas, Svg($"M{Middle - 24} {y}Q{Middle - reach * .6} {y - 12} {Middle - reach} {y}"), 3);
        Line(canvas, Svg($"M{Middle + 24} {y}Q{Middle + reach * .6} {y + 12} {Middle + reach} {y}"), 3);
        Dot(canvas, Middle - reach - 8, y, 4);
        Dot(canvas, Middle + reach + 8, y, 4);
    }
}
