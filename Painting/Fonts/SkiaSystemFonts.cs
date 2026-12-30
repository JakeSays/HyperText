using System;
using System.Collections.Generic;
using SkiaSharp;

namespace HyperText.Painting.Fonts;

// Leaves the search to Skia, which uses Core Text on macOS and DirectWrite on Windows.
internal sealed class SkiaSystemFonts : SystemFonts
{
    private readonly SKFontManager _manager = SKFontManager.Default;

    // The complete name of each font. Only few messages need this list, and its creation reads all fonts.
    private readonly Lazy<Dictionary<string, FontPlace>> _fullNames;

    public SkiaSystemFonts()
    {
        _fullNames = new Lazy<Dictionary<string, FontPlace>>(FindFullNames);
    }

    public override SKTypeface? FindFamily(string name, FontTraits traits)
    {
        return name.Length == 0
            ? SKTypeface.FromFamilyName(null, traits.SkiaStyle)
            : _manager.MatchFamily(name, traits.SkiaStyle);
    }

    public override SKTypeface? FindByFullName(string name)
    {
        return _fullNames.Value.TryGetValue(name, out var place)
            ? LoadFont(place)
            : null;
    }

    public override SKTypeface? FindFallback(FallbackRequest request)
    {
        string[]? languages = request.SearchLanguage.Length == 0
            ? null
            : [request.SearchLanguage];
        var family = request.Family.Length == 0
            ? null
            : request.Family;
        return _manager.MatchCharacter(family, request.Traits.SkiaStyle, languages, request.Character);
    }

    private Dictionary<string, FontPlace> FindFullNames()
    {
        var names = new Dictionary<string, FontPlace>(StringComparer.OrdinalIgnoreCase);
        for (var family = 0; family < _manager.FontFamilyCount; family++)
        {
            using var styles = _manager.GetFontStyles(family);
            for (var style = 0; style < styles.Count; style++)
            {
                using var typeface = styles.CreateTypeface(style);
                if (typeface is null)
                {
                    continue;
                }

                var place = new FontPlace(family, style);
                if (typeface.PostScriptName is { Length: > 0 } name)
                {
                    names.TryAdd(name, place);
                }

                foreach (var fullName in FontFile.FindFullNames(typeface))
                {
                    names.TryAdd(fullName, place);
                }
            }
        }

        return names;
    }

    private SKTypeface? LoadFont(FontPlace place)
    {
        using var styles = _manager.GetFontStyles(place.Family);
        return styles.CreateTypeface(place.Style);
    }

    private readonly struct FontPlace
    {
        // The numbers of the family and of the style in it
        public int Family { get; }

        public int Style { get; }

        public FontPlace(int family, int style)
        {
            Family = family;
            Style = style;
        }
    }
}
