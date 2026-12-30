// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class BorderStyleGroup
{
    public CssValue WebkitBorderImage { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleColor BorderBottomColor { get; set; }

    public CssValue BorderBottomLeftRadius { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BorderBottomRightRadius { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword BorderBottomStyle { get; set; }

    public float BorderBottomWidth { get; set; }

    public CssValue BorderImageOutset { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BorderImageRepeat { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BorderImageSlice { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BorderImageSource { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BorderImageWidth { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleColor BorderLeftColor { get; set; }

    public CssValueKeyword BorderLeftStyle { get; set; }

    public float BorderLeftWidth { get; set; }

    public StyleColor BorderRightColor { get; set; }

    public CssValueKeyword BorderRightStyle { get; set; }

    public float BorderRightWidth { get; set; }

    public CssValue BorderShape { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleColor BorderTopColor { get; set; }

    public CssValue BorderTopLeftRadius { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BorderTopRightRadius { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword BorderTopStyle { get; set; }

    public float BorderTopWidth { get; set; }

    public CssValueKeyword BoxDecorationBreak { get; set; }

    public CssValue CornerBottomLeftShape { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue CornerBottomRightShape { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue CornerTopLeftShape { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue CornerTopRightShape { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleColor OutlineColor { get; set; }

    public float OutlineOffset { get; set; }

    public CssValueKeyword OutlineStyle { get; set; }

    public float OutlineWidth { get; set; }

    public BorderStyleGroup Clone()
    {
        return (BorderStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(BorderStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (!CssValue.AreEqual(WebkitBorderImage, other.WebkitBorderImage)
            || BorderBottomStyle != other.BorderBottomStyle
            || BorderBottomWidth != other.BorderBottomWidth
            || BorderLeftStyle != other.BorderLeftStyle
            || BorderLeftWidth != other.BorderLeftWidth
            || BorderRightStyle != other.BorderRightStyle
            || BorderRightWidth != other.BorderRightWidth
            || BorderTopStyle != other.BorderTopStyle
            || BorderTopWidth != other.BorderTopWidth
            || BoxDecorationBreak != other.BoxDecorationBreak)
        {
            return StyleChange.Layout;
        }

        if (BorderBottomColor != other.BorderBottomColor
            || !CssValue.AreEqual(BorderBottomLeftRadius, other.BorderBottomLeftRadius)
            || !CssValue.AreEqual(BorderBottomRightRadius, other.BorderBottomRightRadius)
            || !CssValue.AreEqual(BorderImageOutset, other.BorderImageOutset)
            || !CssValue.AreEqual(BorderImageRepeat, other.BorderImageRepeat)
            || !CssValue.AreEqual(BorderImageSlice, other.BorderImageSlice)
            || !CssValue.AreEqual(BorderImageSource, other.BorderImageSource)
            || !CssValue.AreEqual(BorderImageWidth, other.BorderImageWidth)
            || BorderLeftColor != other.BorderLeftColor
            || BorderRightColor != other.BorderRightColor
            || !CssValue.AreEqual(BorderShape, other.BorderShape)
            || BorderTopColor != other.BorderTopColor
            || !CssValue.AreEqual(BorderTopLeftRadius, other.BorderTopLeftRadius)
            || !CssValue.AreEqual(BorderTopRightRadius, other.BorderTopRightRadius)
            || !CssValue.AreEqual(CornerBottomLeftShape, other.CornerBottomLeftShape)
            || !CssValue.AreEqual(CornerBottomRightShape, other.CornerBottomRightShape)
            || !CssValue.AreEqual(CornerTopLeftShape, other.CornerTopLeftShape)
            || !CssValue.AreEqual(CornerTopRightShape, other.CornerTopRightShape)
            || OutlineColor != other.OutlineColor
            || OutlineOffset != other.OutlineOffset
            || OutlineStyle != other.OutlineStyle
            || OutlineWidth != other.OutlineWidth)
        {
            return StyleChange.Paint;
        }

        return StyleChange.None;
    }
}
