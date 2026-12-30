// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class ListStyleGroup
{
    public float WebkitBorderHorizontalSpacing { get; set; }

    public float WebkitBorderVerticalSpacing { get; set; }

    public CssValueKeyword BorderCollapse { get; set; }

    public CssValueKeyword CaptionSide { get; set; }

    public CssValueKeyword EmptyCells { get; set; }

    public CssValue ListStyleImage { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ListStylePosition { get; set; }

    public CssValue ListStyleType { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public int Orphans { get; set; }

    public CssValue Quotes { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public int Widows { get; set; }

    public ListStyleGroup Clone()
    {
        return (ListStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(ListStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (WebkitBorderHorizontalSpacing != other.WebkitBorderHorizontalSpacing
            || WebkitBorderVerticalSpacing != other.WebkitBorderVerticalSpacing
            || BorderCollapse != other.BorderCollapse
            || CaptionSide != other.CaptionSide
            || ListStylePosition != other.ListStylePosition
            || !CssValue.AreEqual(ListStyleType, other.ListStyleType)
            || Orphans != other.Orphans
            || !CssValue.AreEqual(Quotes, other.Quotes)
            || Widows != other.Widows)
        {
            return StyleChange.Layout;
        }

        if (EmptyCells != other.EmptyCells
            || !CssValue.AreEqual(ListStyleImage, other.ListStyleImage))
        {
            return StyleChange.Paint;
        }

        return StyleChange.None;
    }
}
