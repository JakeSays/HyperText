using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Style;

// How the size of the font came about. The size of "monospace" is smaller, so a change of the
// family can change the size too.
internal sealed partial class FontStyleGroup
{
    // The size as in the style sheet, before the property "zoom" and before the minimum apply.
    public float SpecifiedSize { get; set; }

    // The place in the table of sizes, or null for any other size.
    public int? SizeIndex { get; set; }

    // Whether the document defines exactly this number of pixels.
    public bool IsAbsoluteSize { get; set; }

    // Whether the list of fonts consists of the word "monospace" alone.
    public bool IsMonospace => FontFamily is CssListValue { Values: [CssKeywordValue { Keyword: CssValueKeyword.Monospace }] };
}
