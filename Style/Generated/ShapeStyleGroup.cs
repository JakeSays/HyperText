// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class ShapeStyleGroup
{
    public CssValueKeyword ClipRule { get; set; }

    public CssValueKeyword ColorInterpolation { get; set; }

    public CssValueKeyword ColorInterpolationFilters { get; set; }

    public CssValueKeyword ColorRendering { get; set; }

    public CssValueKeyword DominantBaseline { get; set; }

    public CssValue Fill { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public float FillOpacity { get; set; }

    public CssValueKeyword FillRule { get; set; }

    public CssValue ImageOrientation { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ImageRendering { get; set; }

    public CssValue MarkerEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue MarkerMid { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue MarkerStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue PaintOrder { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ShapeRendering { get; set; }

    public CssValue Stroke { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue StrokeDasharray { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleLength StrokeDashoffset { get; set; }

    public CssValueKeyword StrokeLinecap { get; set; }

    public CssValueKeyword StrokeLinejoin { get; set; }

    public float StrokeMiterlimit { get; set; }

    public float StrokeOpacity { get; set; }

    public StyleLength StrokeWidth { get; set; }

    public CssValueKeyword TextAnchor { get; set; }

    public ShapeStyleGroup Clone()
    {
        return (ShapeStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(ShapeStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (DominantBaseline != other.DominantBaseline
            || !CssValue.AreEqual(ImageOrientation, other.ImageOrientation)
            || !CssValue.AreEqual(MarkerEnd, other.MarkerEnd)
            || !CssValue.AreEqual(MarkerMid, other.MarkerMid)
            || !CssValue.AreEqual(MarkerStart, other.MarkerStart)
            || StrokeWidth != other.StrokeWidth
            || TextAnchor != other.TextAnchor)
        {
            return StyleChange.Layout;
        }

        if (ClipRule != other.ClipRule
            || ColorInterpolation != other.ColorInterpolation
            || ColorInterpolationFilters != other.ColorInterpolationFilters
            || ColorRendering != other.ColorRendering
            || !CssValue.AreEqual(Fill, other.Fill)
            || FillOpacity != other.FillOpacity
            || FillRule != other.FillRule
            || ImageRendering != other.ImageRendering
            || !CssValue.AreEqual(PaintOrder, other.PaintOrder)
            || ShapeRendering != other.ShapeRendering
            || !CssValue.AreEqual(Stroke, other.Stroke)
            || !CssValue.AreEqual(StrokeDasharray, other.StrokeDasharray)
            || StrokeDashoffset != other.StrokeDashoffset
            || StrokeLinecap != other.StrokeLinecap
            || StrokeLinejoin != other.StrokeLinejoin
            || StrokeMiterlimit != other.StrokeMiterlimit
            || StrokeOpacity != other.StrokeOpacity)
        {
            return StyleChange.Paint;
        }

        return StyleChange.None;
    }
}
