using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Style.Values;

// The lines that an element draws at its text. Descendants show them too, with the color and the
// style of this element.
internal sealed class TextDecoration
{
    public StyleTextLines Lines { get; }

    // The keyword "solid", "double", "dotted", "dashed" or "wavy".
    public CssValueKeyword LineStyle { get; }

    public CssColor Color { get; private set; }

    // A length, or the keyword "auto" or "from-font".
    public StyleLength Thickness { get; }

    public StyleLength UnderlineOffset { get; }

    // How much shorter the line is than the text at its start and at its end. Either both are the
    // keyword "auto" or none of them.
    public StyleLength StartInset { get; }

    public StyleLength EndInset { get; }

    // Whether each part of an element in several lines has complete ends.
    public bool IsCloned { get; }

    // Whether the ends of the line depend on the texts before and after a text.
    public bool HasInsetInSeries => !StartInset.IsAuto && (StartInset != StyleLength.Zero || EndInset != StyleLength.Zero);

    // The inset is the value of the property "text-decoration-inset".
    public TextDecoration(
        StyleTextLines lines,
        CssValueKeyword lineStyle,
        CssColor color,
        StyleLength thickness,
        StyleLength underlineOffset,
        CssValue inset,
        bool isCloned)
    {
        Lines = lines;
        LineStyle = lineStyle;
        Color = color;
        Thickness = thickness;
        UnderlineOffset = underlineOffset;
        IsCloned = isCloned;
        switch (inset)
        {
            case CssPairValue pair:
                StartInset = StyleLength.Create(pair.First);
                EndInset = StyleLength.Create(pair.Second);
                break;
            case CssKeywordValue { Keyword: CssValueKeyword.Auto }:
                StartInset = StyleLength.Auto;
                EndInset = StyleLength.Auto;
                break;
            default:
                StartInset = StyleLength.Zero;
                EndInset = StyleLength.Zero;
                break;
        }
    }

    // How much shorter a line is at both ends with the keyword "auto". The lines of two words
    // beside each other do not touch then.
    public static float FindAutomaticInset(float thickness)
    {
        const float Minimum = 1;
        const float Maximum = 2;
        return float.Clamp(thickness / 2, Minimum, Maximum);
    }

    // The same as a computed value. The thickness that the font recommends is not known here.
    public static CssNumericValue CreateAutomaticInset(StyleLength thickness, float fontSize)
    {
        const float UsualPart = 10;
        var usedThickness = thickness.IsKeyword
            ? fontSize / UsualPart
            : thickness.Resolve(fontSize);
        return CssNumericValue.Create(FindAutomaticInset(usedThickness), CssUnit.Pixel);
    }

    // The same lines in another color
    public TextDecoration WithColor(CssColor color)
    {
        var decoration = (TextDecoration)MemberwiseClone();
        decoration.Color = color;
        return decoration;
    }

    // Whether the lines of both look the same. They can belong to different elements.
    public bool HasSameLook(TextDecoration other)
    {
        return this == other
            || (Lines == other.Lines
                && LineStyle == other.LineStyle
                && Color == other.Color
                && Thickness == other.Thickness
                && UnderlineOffset == other.UnderlineOffset
                && StartInset == other.StartInset
                && EndInset == other.EndInset
                && IsCloned == other.IsCloned);
    }
}
