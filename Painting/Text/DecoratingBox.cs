using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Painting.Fonts;
using HyperText.Style;

namespace HyperText.Painting.Text;

// An element that draws a line at its text and at that of its descendants. The line has the same height everywhere, so its
// place depends on this element instead of the text.
internal readonly struct DecoratingBox
{
    // The place of the content of the element in the block
    public PhysicalOffset Offset { get; }

    public SizedFont Font { get; }

    // The exact size of the font in the style
    public float FontSize { get; }

    public UnderlinePosition UnderlinePosition { get; }

    // Whether the letters are centered on the baseline, as in most vertical lines.
    public bool HasCentralBaseline { get; }

    // The place of the current text among all texts with this line
    public DecoratedPart Part { get; }

    public DecoratingBox(PhysicalOffset offset, ComputedStyle style, SkiaFontProvider fonts)
    {
        Offset = offset;
        Font = fonts.GetFont(style.Font).Primary;
        FontSize = style.Font.FontSize;
        HasCentralBaseline = style.HasCentralBaseline;
        UnderlinePosition = FindUnderlinePosition(style);
    }

    // The same element for one of its texts
    public DecoratingBox(DecoratingBox other, DecoratedPart part)
    {
        this = other;
        Part = part;
    }

    // A line near the baseline would cross upright characters, so it is always at a side of them.
    private static UnderlinePosition FindUnderlinePosition(ComputedStyle style)
    {
        if (!style.HasCentralBaseline)
        {
            if (HasKeyword(style, CssValueKeyword.Under))
            {
                return UnderlinePosition.Under;
            }

            return HasKeyword(style, CssValueKeyword.FromFont)
                ? UnderlinePosition.Font
                : UnderlinePosition.Baseline;
        }

        var isOver = AsianLanguages.Find(style.Language) is AsianLanguage.Japanese or AsianLanguage.Korean
            ? !HasKeyword(style, CssValueKeyword.Left)
            : HasKeyword(style, CssValueKeyword.Right);
        return isOver
            ? UnderlinePosition.Over
            : UnderlinePosition.Under;
    }

    private static bool HasKeyword(ComputedStyle style, CssValueKeyword keyword)
    {
        return style.Text.TextUnderlinePosition switch
        {
            CssKeywordValue single => single.Keyword == keyword,
            CssListValue list => list.Values.Contains(CssKeywordValue.Create(keyword)),
            CssPairValue pair => pair.First == CssKeywordValue.Create(keyword) || pair.Second == CssKeywordValue.Create(keyword),
            _ => false,
        };
    }
}
