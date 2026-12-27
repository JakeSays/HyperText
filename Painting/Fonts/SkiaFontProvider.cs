using System.Collections.Generic;
using Std.Html.Layout.Text;
using Std.Html.Style;

namespace Std.Html.Painting.Fonts;

// Gives the layout access to the fonts of the system. Each document has its own provider, and all of them share the library.
internal sealed class SkiaFontProvider : FontProvider
{
    private const string Hyphen = "\u2010";
    private const string HyphenMinus = "-";
    private const string Ellipsis = "\u2026";
    private const string ThreeDots = "...";

    private readonly FontLibrary _library;
    private readonly FontSettings _settings;
    private readonly FontRendering _rendering;
    private readonly TextShaper _shaper = new();

    // Elements with the same font share the group of properties, so its identity is a fast key.
    private readonly Dictionary<FontStyleGroup, StyledFont> _fonts = new(ReferenceEqualityComparer.Instance);

    public SkiaFontProvider(FontSettings? settings = null, FontRendering? rendering = null, FontLibrary? library = null)
    {
        _settings = settings ?? new FontSettings();
        _rendering = rendering ?? FontRendering.Default;
        _library = library ?? FontLibrary.Shared;
    }

    public StyledFont GetFont(FontStyleGroup group)
    {
        if (!_fonts.TryGetValue(group, out var font))
        {
            font = new StyledFont(_library, _settings, _rendering, group);
            _fonts.Add(group, font);
        }

        return font;
    }

    public override FontMetrics GetMetrics(ComputedStyle style)
    {
        return GetFont(style.Font).Primary.Metrics;
    }

    public override ShapedText Shape(string text, int start, int end, ComputedStyle style, bool isRightToLeft)
    {
        return _shaper.Shape(text, start, end, GetFont(style.Font), isRightToLeft);
    }

    public override void KeepShapes()
    {
        _shaper.KeepShapes();
    }

    public override string GetHyphen(ComputedStyle style)
    {
        return GetFont(style.Font).Primary.Contains(Hyphen[0])
            ? Hyphen
            : HyphenMinus;
    }

    public override string GetEllipsis(ComputedStyle style)
    {
        return GetFont(style.Font).Primary.Contains(Ellipsis[0])
            ? Ellipsis
            : ThreeDots;
    }
}
