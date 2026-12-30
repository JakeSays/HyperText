using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;

namespace HyperText.Style.Anchors;

// Words of the property "position-area" that only differ in their side
internal sealed class AreaWordGroup
{
    // The sides that the words belong to, in their order
    public static readonly ImmutableArray<CssLogicalSide> PhysicalSides =
    [
        CssLogicalSide.Left,
        CssLogicalSide.Right,
        CssLogicalSide.Top,
        CssLogicalSide.Bottom,
    ];

    public static readonly ImmutableArray<CssLogicalSide> LogicalSides =
    [
        CssLogicalSide.InlineStart,
        CssLogicalSide.InlineEnd,
        CssLogicalSide.BlockStart,
        CssLogicalSide.BlockEnd,
    ];

    public static readonly ImmutableArray<AreaWordGroup> All =
    [
        new(AreaWordKind.Physical, false, false, true, CssValueKeyword.Left, CssValueKeyword.Right, CssValueKeyword.Top, CssValueKeyword.Bottom),
        new(
            AreaWordKind.Physical,
            true,
            false,
            true,
            CssValueKeyword.SpanLeft,
            CssValueKeyword.SpanRight,
            CssValueKeyword.SpanTop,
            CssValueKeyword.SpanBottom),
        new(AreaWordKind.Physical, false, false, false, CssValueKeyword.XStart, CssValueKeyword.XEnd, CssValueKeyword.YStart, CssValueKeyword.YEnd),
        new(
            AreaWordKind.Physical,
            true,
            false,
            false,
            CssValueKeyword.SpanXStart,
            CssValueKeyword.SpanXEnd,
            CssValueKeyword.SpanYStart,
            CssValueKeyword.SpanYEnd),
        new(
            AreaWordKind.Physical,
            false,
            true,
            false,
            CssValueKeyword.SelfXStart,
            CssValueKeyword.SelfXEnd,
            CssValueKeyword.SelfYStart,
            CssValueKeyword.SelfYEnd),
        new(
            AreaWordKind.Physical,
            true,
            true,
            false,
            CssValueKeyword.SpanSelfXStart,
            CssValueKeyword.SpanSelfXEnd,
            CssValueKeyword.SpanSelfYStart,
            CssValueKeyword.SpanSelfYEnd),
        new(
            AreaWordKind.Logical,
            false,
            false,
            false,
            CssValueKeyword.InlineStart,
            CssValueKeyword.InlineEnd,
            CssValueKeyword.BlockStart,
            CssValueKeyword.BlockEnd),
        new(
            AreaWordKind.Logical,
            true,
            false,
            false,
            CssValueKeyword.SpanInlineStart,
            CssValueKeyword.SpanInlineEnd,
            CssValueKeyword.SpanBlockStart,
            CssValueKeyword.SpanBlockEnd),
        new(
            AreaWordKind.Logical,
            false,
            true,
            false,
            CssValueKeyword.SelfInlineStart,
            CssValueKeyword.SelfInlineEnd,
            CssValueKeyword.SelfBlockStart,
            CssValueKeyword.SelfBlockEnd),
        new(
            AreaWordKind.Logical,
            true,
            true,
            false,
            CssValueKeyword.SpanSelfInlineStart,
            CssValueKeyword.SpanSelfInlineEnd,
            CssValueKeyword.SpanSelfBlockStart,
            CssValueKeyword.SpanSelfBlockEnd),
        new(AreaWordKind.General, false, false, false, CssValueKeyword.Start, CssValueKeyword.End),
        new(AreaWordKind.General, true, false, false, CssValueKeyword.SpanStart, CssValueKeyword.SpanEnd),
        new(AreaWordKind.General, false, true, false, CssValueKeyword.SelfStart, CssValueKeyword.SelfEnd),
        new(AreaWordKind.General, true, true, false, CssValueKeyword.SpanSelfStart, CssValueKeyword.SpanSelfEnd),
    ];

    public AreaWordKind Kind { get; }

    // See AreaWord.
    public bool IsSpan { get; }

    public bool IsSelf { get; }

    public bool IsPhysicalSide { get; }

    public ImmutableArray<CssValueKeyword> Words { get; }

    private AreaWordGroup(AreaWordKind kind, bool isSpan, bool isSelf, bool isPhysicalSide, params ImmutableArray<CssValueKeyword> words)
    {
        Kind = kind;
        IsSpan = isSpan;
        IsSelf = isSelf;
        IsPhysicalSide = isPhysicalSide;
        Words = words;
    }
}
