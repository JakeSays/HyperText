using System.Collections.Generic;
using System.Threading;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Fonts.Web;

// Applies the properties "font-variation-settings" and "font-palette" to installed fonts. Chrome
// only does this on macOS, and only for the first property. Texts that lack these properties
// therefore look the same as in Chrome everywhere.
internal sealed class InstalledFontVariants
{
    private readonly int _maximumVariantCount;

    // Printing uses the same fonts as the screen, but in another thread.
    private readonly Lock _lock = new();
    private readonly Dictionary<FontFace, WebFontFile> _files = [];

    public InstalledFontVariants(int maximumVariantCount)
    {
        _maximumVariantCount = maximumVariantCount;
    }

    // The description of an installed font. The first call for a font has to read some of its
    // tables.
    public WebFontFile GetFile(FontFace face)
    {
        lock (_lock)
        {
            if (!_files.TryGetValue(face, out var file))
            {
                file = new WebFontFile(face, _maximumVariantCount);
                _files.Add(face, file);
            }

            return file;
        }
    }

    // The font for a style, which is the same one for nearly all texts. The family is the name that
    // the style contains.
    public FontFace FindVariant(FontFace face, string family, FontStyleGroup style, FontPaletteSelector palettes)
    {
        if (style.FontVariationSettings is not CssListValue && style.FontPalette is CssKeywordValue { Keyword: not (CssValueKeyword.Light or CssValueKeyword.Dark) })
        {
            return face;
        }

        var file = GetFile(face);
        var colors = file.Palettes is null
            ? null
            : palettes.FindColors(style.FontPalette, family, file.Palettes);
        var selector = new AxisSelector(file, FontCapabilities.Automatic, FontRequest.Create(style));
        if (selector.ChangesAxis(style.FontVariationSettings) || (colors is not null && !file.Axes.IsEmpty))
        {
            selector.SelectStyle();
            selector.ApplySettings(style.FontVariationSettings);
        }

        return file.GetVariant(selector.Axes, colors);
    }
}
