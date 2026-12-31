using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Fonts.Web;
using SkiaSharp;

namespace HyperText.Fonts;

// The fonts from the files of an application, optionally together with those of the system. Added
// fonts are more important than installed ones with the same name.
internal sealed class AddedFonts : SystemFonts
{
    private readonly ImmutableArray<AddedFont> _fonts;

    // The installed fonts, or null if only the added ones count
    private readonly SystemFonts? _installed;

    public AddedFonts(ImmutableArray<AddedFont> fonts, SystemFonts? installed)
    {
        _fonts = fonts;
        _installed = installed;
    }

    public override SKTypeface? FindFamily(string name, FontTraits traits)
    {
        var isUsualFont = name.Length == 0;
        if (!isUsualFont && FindBest(name, traits) is { } added)
        {
            return added;
        }

        if (_installed is not null)
        {
            return _installed.FindFamily(name, traits);
        }

        // The first added font replaces everything that is missing.
        return isUsualFont && !_fonts.IsEmpty
            ? FindBest(_fonts[0].Family, traits)
            : null;
    }

    public override SKTypeface? FindByFullName(string name)
    {
        foreach (var font in _fonts)
        {
            if (font.HasFullName(name))
            {
                return font.FindTypeface(CreateRequest(new FontTraits(font.Weight, SKFontStyleWidth.Normal, false)));
            }
        }

        return _installed?.FindByFullName(name);
    }

    public override SKTypeface? FindFallback(FallbackRequest request)
    {
        foreach (var font in _fonts)
        {
            if (font.Contains(request.Character))
            {
                return FindBest(font.Family, request.Traits, request.Character);
            }
        }

        return _installed?.FindFallback(request);
    }

    private static FontRequest CreateRequest(FontTraits traits)
    {
        var slant = traits.IsItalic
            ? FontRequest.ItalicSlant
            : 0;
        return new FontRequest(traits.Weight, AddedFont.FindWidth(traits.Width), slant, traits.IsItalic);
    }

    // The font of a family that is closest to a style, by the rules of CSS. If a character is
    // given, the font has to contain it.
    private SKTypeface? FindBest(string family, FontTraits traits, int? character = null)
    {
        var candidates = new List<AddedFont>();
        FontCapabilities? bounds = null;
        foreach (var font in _fonts)
        {
            if (family.Equals(font.Family, StringComparison.OrdinalIgnoreCase) && (character is null || font.Contains(character.Value)))
            {
                candidates.Add(font);
                bounds = bounds?.Unite(font.Capabilities) ?? font.Capabilities;
            }
        }

        if (bounds is null)
        {
            return null;
        }

        var request = CreateRequest(traits);
        var matcher = new FontMatcher(request, bounds.Value);
        var best = candidates[0];
        foreach (var candidate in candidates)
        {
            if (matcher.IsBetter(candidate.Capabilities, best.Capabilities))
            {
                best = candidate;
            }
        }

        return best.FindTypeface(request);
    }
}
