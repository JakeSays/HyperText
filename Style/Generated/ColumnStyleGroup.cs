// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class ColumnStyleGroup
{
    public CssValueKeyword BreakAfter { get; set; }

    public CssValueKeyword BreakBefore { get; set; }

    public CssValueKeyword BreakInside { get; set; }

    public StyleLength ColumnCount { get; set; }

    public CssValueKeyword ColumnFill { get; set; }

    public StyleLength ColumnHeight { get; set; }

    public CssValueKeyword ColumnRuleBreak { get; set; }

    public CssValue ColumnRuleColor { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ColumnRuleInsetCapEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ColumnRuleInsetCapStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ColumnRuleInsetJunctionEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ColumnRuleInsetJunctionStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ColumnRuleStyle { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ColumnRuleVisibilityItems { get; set; }

    public CssValue ColumnRuleWidth { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ColumnSpan { get; set; }

    public StyleLength ColumnWidth { get; set; }

    public CssValueKeyword ColumnWrap { get; set; }

    public CssValue Page { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword PageMarginSafety { get; set; }

    public CssValueKeyword PageOrientation { get; set; }

    public CssValueKeyword RowRuleBreak { get; set; }

    public CssValue RowRuleColor { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue RowRuleInsetCapEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue RowRuleInsetCapStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue RowRuleInsetJunctionEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue RowRuleInsetJunctionStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue RowRuleStyle { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword RowRuleVisibilityItems { get; set; }

    public CssValue RowRuleWidth { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword RuleOverlap { get; set; }

    public CssValue Size { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public ColumnStyleGroup Clone()
    {
        return (ColumnStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(ColumnStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (BreakAfter != other.BreakAfter
            || BreakBefore != other.BreakBefore
            || BreakInside != other.BreakInside
            || ColumnCount != other.ColumnCount
            || ColumnFill != other.ColumnFill
            || ColumnHeight != other.ColumnHeight
            || !CssValue.AreEqual(ColumnRuleInsetCapEnd, other.ColumnRuleInsetCapEnd)
            || !CssValue.AreEqual(ColumnRuleInsetCapStart, other.ColumnRuleInsetCapStart)
            || !CssValue.AreEqual(ColumnRuleInsetJunctionEnd, other.ColumnRuleInsetJunctionEnd)
            || !CssValue.AreEqual(ColumnRuleInsetJunctionStart, other.ColumnRuleInsetJunctionStart)
            || !CssValue.AreEqual(ColumnRuleStyle, other.ColumnRuleStyle)
            || ColumnRuleVisibilityItems != other.ColumnRuleVisibilityItems
            || !CssValue.AreEqual(ColumnRuleWidth, other.ColumnRuleWidth)
            || ColumnSpan != other.ColumnSpan
            || ColumnWidth != other.ColumnWidth
            || ColumnWrap != other.ColumnWrap
            || !CssValue.AreEqual(Page, other.Page)
            || PageMarginSafety != other.PageMarginSafety
            || PageOrientation != other.PageOrientation
            || !CssValue.AreEqual(RowRuleInsetCapEnd, other.RowRuleInsetCapEnd)
            || !CssValue.AreEqual(RowRuleInsetCapStart, other.RowRuleInsetCapStart)
            || !CssValue.AreEqual(RowRuleInsetJunctionEnd, other.RowRuleInsetJunctionEnd)
            || !CssValue.AreEqual(RowRuleInsetJunctionStart, other.RowRuleInsetJunctionStart)
            || !CssValue.AreEqual(RowRuleStyle, other.RowRuleStyle)
            || RowRuleVisibilityItems != other.RowRuleVisibilityItems
            || !CssValue.AreEqual(RowRuleWidth, other.RowRuleWidth)
            || !CssValue.AreEqual(Size, other.Size))
        {
            return StyleChange.Layout;
        }

        if (ColumnRuleBreak != other.ColumnRuleBreak
            || !CssValue.AreEqual(ColumnRuleColor, other.ColumnRuleColor)
            || RowRuleBreak != other.RowRuleBreak
            || !CssValue.AreEqual(RowRuleColor, other.RowRuleColor)
            || RuleOverlap != other.RuleOverlap)
        {
            return StyleChange.Paint;
        }

        return StyleChange.None;
    }
}
