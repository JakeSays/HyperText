// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class DecorationStyleGroup
{
    public StyleColor TextDecorationColor { get; set; }

    public CssValue TextDecorationInset { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleTextLines TextDecorationLine { get; set; }

    public CssValueKeyword TextDecorationStyle { get; set; }

    public StyleLength TextDecorationThickness { get; set; }

    public DecorationStyleGroup Clone()
    {
        return (DecorationStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(DecorationStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (TextDecorationColor != other.TextDecorationColor
            || !CssValue.AreEqual(TextDecorationInset, other.TextDecorationInset)
            || TextDecorationLine != other.TextDecorationLine
            || TextDecorationStyle != other.TextDecorationStyle
            || TextDecorationThickness != other.TextDecorationThickness)
        {
            return StyleChange.Paint;
        }

        return StyleChange.None;
    }
}
