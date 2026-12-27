using Std.Html.Css;
using Std.Html.Css.Colors;

namespace Std.Html.Style.Values;

// The lines that an element draws at its text. Descendants show them too, with the color and the style of this element.
internal sealed class TextDecoration
{
    public StyleTextLines Lines { get; }

    // The keyword "solid", "double", "dotted", "dashed" or "wavy".
    public CssValueKeyword LineStyle { get; }

    public CssColor Color { get; }

    // A length, or the keyword "auto" or "from-font".
    public StyleLength Thickness { get; }

    public StyleLength UnderlineOffset { get; }

    public TextDecoration(StyleTextLines lines, CssValueKeyword lineStyle, CssColor color, StyleLength thickness, StyleLength underlineOffset)
    {
        Lines = lines;
        LineStyle = lineStyle;
        Color = color;
        Thickness = thickness;
        UnderlineOffset = underlineOffset;
    }
}
