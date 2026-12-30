using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Rules;
using HyperText.Style;

namespace HyperText.Painting.Fonts.Web;

// All fonts of the style sheets of a document
internal sealed class WebFontCollection
{
    private readonly Dictionary<string, WebFontFamily> _families = new(StringComparer.OrdinalIgnoreCase);
    private readonly WebFontContext _context;

    // The names for font features. They also apply to installed fonts.
    public FontAlternates Alternates => _context.Alternates;

    public WebFontCollection(ImmutableArray<CssDescriptorRule> rules, WebFontContext context)
    {
        _context = context;
        foreach (var rule in rules)
        {
            if (WebFont.Create(rule) is not { } font)
            {
                continue;
            }

            if (!_families.TryGetValue(font.Family, out var family))
            {
                family = new WebFontFamily();
                _families.Add(font.Family, family);
            }

            family.Add(font);
        }
    }

    // An installed font with the axes and colors of a style. The family is the name that the style contains.
    public FontFace FindVariant(FontFace installedFont, string family, FontStyleGroup style)
    {
        return _context.Store.InstalledFonts.FindVariant(installedFont, family, style, _context.Palettes);
    }

    // The fonts of a family for a style, with the most important one first. The list is empty if the style sheets do not define the family, or
    // if none of its files is available.
    public List<FontCandidate> FindCandidates(string family, FontStyleGroup style, float size)
    {
        var candidates = new List<FontCandidate>();
        if (!_families.TryGetValue(family, out var fonts))
        {
            return candidates;
        }

        var request = FontRequest.Create(style);
        var group = fonts.FindBest(request);
        for (var i = group.Count; i >= 1; i--)
        {
            if (group[i - 1].CreateCandidate(_context, style, request, size) is { } candidate)
            {
                candidates.Add(candidate);
            }
        }

        return candidates;
    }
}
