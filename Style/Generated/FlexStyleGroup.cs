// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class FlexStyleGroup
{
    public CssValueKeyword WebkitBoxAlign { get; set; }

    public CssValueKeyword WebkitBoxDirection { get; set; }

    public float WebkitBoxFlex { get; set; }

    public int WebkitBoxOrdinalGroup { get; set; }

    public CssValueKeyword WebkitBoxOrient { get; set; }

    public CssValueKeyword WebkitBoxPack { get; set; }

    public CssValue AlignContent { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AlignItems { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AlignSelf { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleLength ColumnGap { get; set; }

    public StyleLength FlexBasis { get; set; }

    public CssValueKeyword FlexDirection { get; set; }

    public float FlexGrow { get; set; }

    public int FlexLineCount { get; set; }

    public float FlexShrink { get; set; }

    public CssValue FlexWrap { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue GridAutoColumns { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue GridAutoFlow { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue GridAutoRows { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue GridColumnEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue GridColumnStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue GridRowEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue GridRowStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue GridTemplateAreas { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue GridTemplateColumns { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue GridTemplateRows { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue JustifyContent { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue JustifyItems { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue JustifySelf { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public int Order { get; set; }

    public StyleLength RowGap { get; set; }

    public FlexStyleGroup Clone()
    {
        return (FlexStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(FlexStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (WebkitBoxAlign != other.WebkitBoxAlign
            || WebkitBoxDirection != other.WebkitBoxDirection
            || WebkitBoxFlex != other.WebkitBoxFlex
            || WebkitBoxOrdinalGroup != other.WebkitBoxOrdinalGroup
            || WebkitBoxOrient != other.WebkitBoxOrient
            || WebkitBoxPack != other.WebkitBoxPack
            || !CssValue.AreEqual(AlignContent, other.AlignContent)
            || !CssValue.AreEqual(AlignItems, other.AlignItems)
            || !CssValue.AreEqual(AlignSelf, other.AlignSelf)
            || ColumnGap != other.ColumnGap
            || FlexBasis != other.FlexBasis
            || FlexDirection != other.FlexDirection
            || FlexGrow != other.FlexGrow
            || FlexLineCount != other.FlexLineCount
            || FlexShrink != other.FlexShrink
            || !CssValue.AreEqual(FlexWrap, other.FlexWrap)
            || !CssValue.AreEqual(GridAutoColumns, other.GridAutoColumns)
            || !CssValue.AreEqual(GridAutoFlow, other.GridAutoFlow)
            || !CssValue.AreEqual(GridAutoRows, other.GridAutoRows)
            || !CssValue.AreEqual(GridColumnEnd, other.GridColumnEnd)
            || !CssValue.AreEqual(GridColumnStart, other.GridColumnStart)
            || !CssValue.AreEqual(GridRowEnd, other.GridRowEnd)
            || !CssValue.AreEqual(GridRowStart, other.GridRowStart)
            || !CssValue.AreEqual(GridTemplateAreas, other.GridTemplateAreas)
            || !CssValue.AreEqual(GridTemplateColumns, other.GridTemplateColumns)
            || !CssValue.AreEqual(GridTemplateRows, other.GridTemplateRows)
            || !CssValue.AreEqual(JustifyContent, other.JustifyContent)
            || !CssValue.AreEqual(JustifyItems, other.JustifyItems)
            || !CssValue.AreEqual(JustifySelf, other.JustifySelf)
            || Order != other.Order
            || RowGap != other.RowGap)
        {
            return StyleChange.Layout;
        }

        return StyleChange.None;
    }
}
