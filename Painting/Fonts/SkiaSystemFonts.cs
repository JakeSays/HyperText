using SkiaSharp;

namespace Std.Html.Painting.Fonts;

// Leaves the search to Skia, which uses DirectWrite on Windows and Core Text on macOS.
internal sealed class SkiaSystemFonts : SystemFonts
{
    private readonly SKFontManager _manager = SKFontManager.Default;

    public override SKTypeface? FindFamily(string name, FontTraits traits)
    {
        return name.Length == 0
            ? SKTypeface.FromFamilyName(null, traits.SkiaStyle)
            : _manager.MatchFamily(name, traits.SkiaStyle);
    }

    public override SKTypeface? FindFallback(int character, FontTraits traits, string language)
    {
        string[]? languages = language.Length == 0
            ? null
            : [language];
        return _manager.MatchCharacter(null, traits.SkiaStyle, languages, character);
    }
}
