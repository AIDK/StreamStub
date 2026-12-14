using SkiaSharp;

namespace StreamStub.Worker.Printing;

// Loads typefaces for one render and finds an installed fallback when a font lacks a character.
internal sealed class SlipFonts : IDisposable
{
    private readonly List<SKTypeface> _owned = [];
    private SKTypeface? _headline;
    private SKTypeface? _body;
    private SKTypeface? _italic;

    public SKTypeface Get(string family, SKFontStyle? style = null)
    {
        var face = SKTypeface.FromFamilyName(family, style ?? SKFontStyle.Normal);
        _owned.Add(face);
        return face;
    }

    // Names are checked against Georgia; every style falls back to an installed font per character the same way.
    public bool CanDraw(string text)
    {
        _headline ??= Get("Georgia", SKFontStyle.Bold);
        _body ??= Get("Georgia");
        _italic ??= Get("Georgia", SKFontStyle.Italic);

        return Cover(_headline, text) is not null && Cover(_body, text) is not null && Cover(_italic, text) is not null;
    }

    // The face to draw with: the preferred one if it has every glyph, otherwise an installed font that does.
    public SKTypeface For(SKTypeface preferred, string text) => Cover(preferred, text) ?? preferred;

    private SKTypeface? Cover(SKTypeface preferred, string text)
    {
        if (HasGlyphs(preferred, text))
            return preferred;

        foreach (var rune in text.EnumerateRunes())
        {
            if (HasGlyphs(preferred, rune.ToString()))
                continue;

            var fallback = SKFontManager.Default.MatchCharacter(preferred.FamilyName, preferred.FontStyle, null, rune.Value);
            if (fallback is not null && HasGlyphs(fallback, text))
            {
                _owned.Add(fallback);
                return fallback;
            }

            fallback?.Dispose();
            return null;
        }

        return null;
    }

    // Glyph id 0 is the font's "missing character" box.
    private static bool HasGlyphs(SKTypeface face, string text)
    {
        using var font = new SKFont(face);
        return font.GetGlyphs(text).All(glyph => glyph != 0);
    }

    public void Dispose()
    {
        foreach (var face in _owned)
            face.Dispose();
    }
}
