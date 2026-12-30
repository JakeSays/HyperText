// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using System;
using HyperText.Css.Properties;

namespace HyperText.Css;

// Groups of properties for the sides of a box, such as "margin-left" and "margin-inline-start".
internal static class CssLogicalProperties
{
    // The result is null if the property does not belong to such a group.
    public static CssLogicalSide? FindSide(CssPropertyId property)
    {
        switch (property)
        {
            case CssPropertyId.BlockSize:
            case CssPropertyId.ContainIntrinsicBlockSize:
            case CssPropertyId.MaxBlockSize:
            case CssPropertyId.MinBlockSize:
            case CssPropertyId.OverflowBlock:
            case CssPropertyId.OverscrollBehaviorBlock:
                return CssLogicalSide.Block;
            case CssPropertyId.BorderBlockEndColor:
            case CssPropertyId.BorderBlockEndStyle:
            case CssPropertyId.BorderBlockEndWidth:
            case CssPropertyId.InsetBlockEnd:
            case CssPropertyId.MarginBlockEnd:
            case CssPropertyId.PaddingBlockEnd:
            case CssPropertyId.ScrollMarginBlockEnd:
            case CssPropertyId.ScrollPaddingBlockEnd:
                return CssLogicalSide.BlockEnd;
            case CssPropertyId.BorderBlockStartColor:
            case CssPropertyId.BorderBlockStartStyle:
            case CssPropertyId.BorderBlockStartWidth:
            case CssPropertyId.InsetBlockStart:
            case CssPropertyId.MarginBlockStart:
            case CssPropertyId.PaddingBlockStart:
            case CssPropertyId.ScrollMarginBlockStart:
            case CssPropertyId.ScrollPaddingBlockStart:
                return CssLogicalSide.BlockStart;
            case CssPropertyId.BorderBottomColor:
            case CssPropertyId.BorderBottomStyle:
            case CssPropertyId.BorderBottomWidth:
            case CssPropertyId.Bottom:
            case CssPropertyId.MarginBottom:
            case CssPropertyId.PaddingBottom:
            case CssPropertyId.ScrollMarginBottom:
            case CssPropertyId.ScrollPaddingBottom:
                return CssLogicalSide.Bottom;
            case CssPropertyId.BorderBottomLeftRadius:
            case CssPropertyId.CornerBottomLeftShape:
                return CssLogicalSide.BottomLeft;
            case CssPropertyId.BorderBottomRightRadius:
            case CssPropertyId.CornerBottomRightShape:
                return CssLogicalSide.BottomRight;
            case CssPropertyId.BorderEndEndRadius:
            case CssPropertyId.CornerEndEndShape:
                return CssLogicalSide.EndEnd;
            case CssPropertyId.BorderEndStartRadius:
            case CssPropertyId.CornerEndStartShape:
                return CssLogicalSide.EndStart;
            case CssPropertyId.ContainIntrinsicWidth:
            case CssPropertyId.MaxWidth:
            case CssPropertyId.MinWidth:
            case CssPropertyId.OverflowX:
            case CssPropertyId.OverscrollBehaviorX:
            case CssPropertyId.Width:
                return CssLogicalSide.Horizontal;
            case CssPropertyId.ContainIntrinsicInlineSize:
            case CssPropertyId.InlineSize:
            case CssPropertyId.MaxInlineSize:
            case CssPropertyId.MinInlineSize:
            case CssPropertyId.OverflowInline:
            case CssPropertyId.OverscrollBehaviorInline:
                return CssLogicalSide.Inline;
            case CssPropertyId.BorderInlineEndColor:
            case CssPropertyId.BorderInlineEndStyle:
            case CssPropertyId.BorderInlineEndWidth:
            case CssPropertyId.InsetInlineEnd:
            case CssPropertyId.MarginInlineEnd:
            case CssPropertyId.PaddingInlineEnd:
            case CssPropertyId.ScrollMarginInlineEnd:
            case CssPropertyId.ScrollPaddingInlineEnd:
                return CssLogicalSide.InlineEnd;
            case CssPropertyId.BorderInlineStartColor:
            case CssPropertyId.BorderInlineStartStyle:
            case CssPropertyId.BorderInlineStartWidth:
            case CssPropertyId.InsetInlineStart:
            case CssPropertyId.MarginInlineStart:
            case CssPropertyId.PaddingInlineStart:
            case CssPropertyId.ScrollMarginInlineStart:
            case CssPropertyId.ScrollPaddingInlineStart:
                return CssLogicalSide.InlineStart;
            case CssPropertyId.BorderLeftColor:
            case CssPropertyId.BorderLeftStyle:
            case CssPropertyId.BorderLeftWidth:
            case CssPropertyId.Left:
            case CssPropertyId.MarginLeft:
            case CssPropertyId.PaddingLeft:
            case CssPropertyId.ScrollMarginLeft:
            case CssPropertyId.ScrollPaddingLeft:
                return CssLogicalSide.Left;
            case CssPropertyId.BorderRightColor:
            case CssPropertyId.BorderRightStyle:
            case CssPropertyId.BorderRightWidth:
            case CssPropertyId.MarginRight:
            case CssPropertyId.PaddingRight:
            case CssPropertyId.Right:
            case CssPropertyId.ScrollMarginRight:
            case CssPropertyId.ScrollPaddingRight:
                return CssLogicalSide.Right;
            case CssPropertyId.BorderStartEndRadius:
            case CssPropertyId.CornerStartEndShape:
                return CssLogicalSide.StartEnd;
            case CssPropertyId.BorderStartStartRadius:
            case CssPropertyId.CornerStartStartShape:
                return CssLogicalSide.StartStart;
            case CssPropertyId.BorderTopColor:
            case CssPropertyId.BorderTopStyle:
            case CssPropertyId.BorderTopWidth:
            case CssPropertyId.MarginTop:
            case CssPropertyId.PaddingTop:
            case CssPropertyId.ScrollMarginTop:
            case CssPropertyId.ScrollPaddingTop:
            case CssPropertyId.Top:
                return CssLogicalSide.Top;
            case CssPropertyId.BorderTopLeftRadius:
            case CssPropertyId.CornerTopLeftShape:
                return CssLogicalSide.TopLeft;
            case CssPropertyId.BorderTopRightRadius:
            case CssPropertyId.CornerTopRightShape:
                return CssLogicalSide.TopRight;
            case CssPropertyId.ContainIntrinsicHeight:
            case CssPropertyId.Height:
            case CssPropertyId.MaxHeight:
            case CssPropertyId.MinHeight:
            case CssPropertyId.OverflowY:
            case CssPropertyId.OverscrollBehaviorY:
                return CssLogicalSide.Vertical;
            default:
                return null;
        }
    }

    // The property for another side of the same group.
    public static CssPropertyId GetProperty(CssPropertyId property, CssLogicalSide side)
    {
        switch (property)
        {
            case CssPropertyId.BorderBlockEndColor:
            case CssPropertyId.BorderBlockStartColor:
            case CssPropertyId.BorderBottomColor:
            case CssPropertyId.BorderInlineEndColor:
            case CssPropertyId.BorderInlineStartColor:
            case CssPropertyId.BorderLeftColor:
            case CssPropertyId.BorderRightColor:
            case CssPropertyId.BorderTopColor:
                return side switch
                {
                    CssLogicalSide.BlockEnd => CssPropertyId.BorderBlockEndColor,
                    CssLogicalSide.BlockStart => CssPropertyId.BorderBlockStartColor,
                    CssLogicalSide.Bottom => CssPropertyId.BorderBottomColor,
                    CssLogicalSide.InlineEnd => CssPropertyId.BorderInlineEndColor,
                    CssLogicalSide.InlineStart => CssPropertyId.BorderInlineStartColor,
                    CssLogicalSide.Left => CssPropertyId.BorderLeftColor,
                    CssLogicalSide.Right => CssPropertyId.BorderRightColor,
                    CssLogicalSide.Top => CssPropertyId.BorderTopColor,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.BorderBottomLeftRadius:
            case CssPropertyId.BorderBottomRightRadius:
            case CssPropertyId.BorderEndEndRadius:
            case CssPropertyId.BorderEndStartRadius:
            case CssPropertyId.BorderStartEndRadius:
            case CssPropertyId.BorderStartStartRadius:
            case CssPropertyId.BorderTopLeftRadius:
            case CssPropertyId.BorderTopRightRadius:
                return side switch
                {
                    CssLogicalSide.BottomLeft => CssPropertyId.BorderBottomLeftRadius,
                    CssLogicalSide.BottomRight => CssPropertyId.BorderBottomRightRadius,
                    CssLogicalSide.EndEnd => CssPropertyId.BorderEndEndRadius,
                    CssLogicalSide.EndStart => CssPropertyId.BorderEndStartRadius,
                    CssLogicalSide.StartEnd => CssPropertyId.BorderStartEndRadius,
                    CssLogicalSide.StartStart => CssPropertyId.BorderStartStartRadius,
                    CssLogicalSide.TopLeft => CssPropertyId.BorderTopLeftRadius,
                    CssLogicalSide.TopRight => CssPropertyId.BorderTopRightRadius,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.BorderBlockEndStyle:
            case CssPropertyId.BorderBlockStartStyle:
            case CssPropertyId.BorderBottomStyle:
            case CssPropertyId.BorderInlineEndStyle:
            case CssPropertyId.BorderInlineStartStyle:
            case CssPropertyId.BorderLeftStyle:
            case CssPropertyId.BorderRightStyle:
            case CssPropertyId.BorderTopStyle:
                return side switch
                {
                    CssLogicalSide.BlockEnd => CssPropertyId.BorderBlockEndStyle,
                    CssLogicalSide.BlockStart => CssPropertyId.BorderBlockStartStyle,
                    CssLogicalSide.Bottom => CssPropertyId.BorderBottomStyle,
                    CssLogicalSide.InlineEnd => CssPropertyId.BorderInlineEndStyle,
                    CssLogicalSide.InlineStart => CssPropertyId.BorderInlineStartStyle,
                    CssLogicalSide.Left => CssPropertyId.BorderLeftStyle,
                    CssLogicalSide.Right => CssPropertyId.BorderRightStyle,
                    CssLogicalSide.Top => CssPropertyId.BorderTopStyle,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.BorderBlockEndWidth:
            case CssPropertyId.BorderBlockStartWidth:
            case CssPropertyId.BorderBottomWidth:
            case CssPropertyId.BorderInlineEndWidth:
            case CssPropertyId.BorderInlineStartWidth:
            case CssPropertyId.BorderLeftWidth:
            case CssPropertyId.BorderRightWidth:
            case CssPropertyId.BorderTopWidth:
                return side switch
                {
                    CssLogicalSide.BlockEnd => CssPropertyId.BorderBlockEndWidth,
                    CssLogicalSide.BlockStart => CssPropertyId.BorderBlockStartWidth,
                    CssLogicalSide.Bottom => CssPropertyId.BorderBottomWidth,
                    CssLogicalSide.InlineEnd => CssPropertyId.BorderInlineEndWidth,
                    CssLogicalSide.InlineStart => CssPropertyId.BorderInlineStartWidth,
                    CssLogicalSide.Left => CssPropertyId.BorderLeftWidth,
                    CssLogicalSide.Right => CssPropertyId.BorderRightWidth,
                    CssLogicalSide.Top => CssPropertyId.BorderTopWidth,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.ContainIntrinsicBlockSize:
            case CssPropertyId.ContainIntrinsicHeight:
            case CssPropertyId.ContainIntrinsicInlineSize:
            case CssPropertyId.ContainIntrinsicWidth:
                return side switch
                {
                    CssLogicalSide.Block => CssPropertyId.ContainIntrinsicBlockSize,
                    CssLogicalSide.Horizontal => CssPropertyId.ContainIntrinsicWidth,
                    CssLogicalSide.Inline => CssPropertyId.ContainIntrinsicInlineSize,
                    CssLogicalSide.Vertical => CssPropertyId.ContainIntrinsicHeight,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.CornerBottomLeftShape:
            case CssPropertyId.CornerBottomRightShape:
            case CssPropertyId.CornerEndEndShape:
            case CssPropertyId.CornerEndStartShape:
            case CssPropertyId.CornerStartEndShape:
            case CssPropertyId.CornerStartStartShape:
            case CssPropertyId.CornerTopLeftShape:
            case CssPropertyId.CornerTopRightShape:
                return side switch
                {
                    CssLogicalSide.BottomLeft => CssPropertyId.CornerBottomLeftShape,
                    CssLogicalSide.BottomRight => CssPropertyId.CornerBottomRightShape,
                    CssLogicalSide.EndEnd => CssPropertyId.CornerEndEndShape,
                    CssLogicalSide.EndStart => CssPropertyId.CornerEndStartShape,
                    CssLogicalSide.StartEnd => CssPropertyId.CornerStartEndShape,
                    CssLogicalSide.StartStart => CssPropertyId.CornerStartStartShape,
                    CssLogicalSide.TopLeft => CssPropertyId.CornerTopLeftShape,
                    CssLogicalSide.TopRight => CssPropertyId.CornerTopRightShape,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.Bottom:
            case CssPropertyId.InsetBlockEnd:
            case CssPropertyId.InsetBlockStart:
            case CssPropertyId.InsetInlineEnd:
            case CssPropertyId.InsetInlineStart:
            case CssPropertyId.Left:
            case CssPropertyId.Right:
            case CssPropertyId.Top:
                return side switch
                {
                    CssLogicalSide.BlockEnd => CssPropertyId.InsetBlockEnd,
                    CssLogicalSide.BlockStart => CssPropertyId.InsetBlockStart,
                    CssLogicalSide.Bottom => CssPropertyId.Bottom,
                    CssLogicalSide.InlineEnd => CssPropertyId.InsetInlineEnd,
                    CssLogicalSide.InlineStart => CssPropertyId.InsetInlineStart,
                    CssLogicalSide.Left => CssPropertyId.Left,
                    CssLogicalSide.Right => CssPropertyId.Right,
                    CssLogicalSide.Top => CssPropertyId.Top,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.MarginBlockEnd:
            case CssPropertyId.MarginBlockStart:
            case CssPropertyId.MarginBottom:
            case CssPropertyId.MarginInlineEnd:
            case CssPropertyId.MarginInlineStart:
            case CssPropertyId.MarginLeft:
            case CssPropertyId.MarginRight:
            case CssPropertyId.MarginTop:
                return side switch
                {
                    CssLogicalSide.BlockEnd => CssPropertyId.MarginBlockEnd,
                    CssLogicalSide.BlockStart => CssPropertyId.MarginBlockStart,
                    CssLogicalSide.Bottom => CssPropertyId.MarginBottom,
                    CssLogicalSide.InlineEnd => CssPropertyId.MarginInlineEnd,
                    CssLogicalSide.InlineStart => CssPropertyId.MarginInlineStart,
                    CssLogicalSide.Left => CssPropertyId.MarginLeft,
                    CssLogicalSide.Right => CssPropertyId.MarginRight,
                    CssLogicalSide.Top => CssPropertyId.MarginTop,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.MaxBlockSize:
            case CssPropertyId.MaxHeight:
            case CssPropertyId.MaxInlineSize:
            case CssPropertyId.MaxWidth:
                return side switch
                {
                    CssLogicalSide.Block => CssPropertyId.MaxBlockSize,
                    CssLogicalSide.Horizontal => CssPropertyId.MaxWidth,
                    CssLogicalSide.Inline => CssPropertyId.MaxInlineSize,
                    CssLogicalSide.Vertical => CssPropertyId.MaxHeight,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.MinBlockSize:
            case CssPropertyId.MinHeight:
            case CssPropertyId.MinInlineSize:
            case CssPropertyId.MinWidth:
                return side switch
                {
                    CssLogicalSide.Block => CssPropertyId.MinBlockSize,
                    CssLogicalSide.Horizontal => CssPropertyId.MinWidth,
                    CssLogicalSide.Inline => CssPropertyId.MinInlineSize,
                    CssLogicalSide.Vertical => CssPropertyId.MinHeight,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.OverflowBlock:
            case CssPropertyId.OverflowInline:
            case CssPropertyId.OverflowX:
            case CssPropertyId.OverflowY:
                return side switch
                {
                    CssLogicalSide.Block => CssPropertyId.OverflowBlock,
                    CssLogicalSide.Horizontal => CssPropertyId.OverflowX,
                    CssLogicalSide.Inline => CssPropertyId.OverflowInline,
                    CssLogicalSide.Vertical => CssPropertyId.OverflowY,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.OverscrollBehaviorBlock:
            case CssPropertyId.OverscrollBehaviorInline:
            case CssPropertyId.OverscrollBehaviorX:
            case CssPropertyId.OverscrollBehaviorY:
                return side switch
                {
                    CssLogicalSide.Block => CssPropertyId.OverscrollBehaviorBlock,
                    CssLogicalSide.Horizontal => CssPropertyId.OverscrollBehaviorX,
                    CssLogicalSide.Inline => CssPropertyId.OverscrollBehaviorInline,
                    CssLogicalSide.Vertical => CssPropertyId.OverscrollBehaviorY,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.PaddingBlockEnd:
            case CssPropertyId.PaddingBlockStart:
            case CssPropertyId.PaddingBottom:
            case CssPropertyId.PaddingInlineEnd:
            case CssPropertyId.PaddingInlineStart:
            case CssPropertyId.PaddingLeft:
            case CssPropertyId.PaddingRight:
            case CssPropertyId.PaddingTop:
                return side switch
                {
                    CssLogicalSide.BlockEnd => CssPropertyId.PaddingBlockEnd,
                    CssLogicalSide.BlockStart => CssPropertyId.PaddingBlockStart,
                    CssLogicalSide.Bottom => CssPropertyId.PaddingBottom,
                    CssLogicalSide.InlineEnd => CssPropertyId.PaddingInlineEnd,
                    CssLogicalSide.InlineStart => CssPropertyId.PaddingInlineStart,
                    CssLogicalSide.Left => CssPropertyId.PaddingLeft,
                    CssLogicalSide.Right => CssPropertyId.PaddingRight,
                    CssLogicalSide.Top => CssPropertyId.PaddingTop,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.ScrollMarginBlockEnd:
            case CssPropertyId.ScrollMarginBlockStart:
            case CssPropertyId.ScrollMarginBottom:
            case CssPropertyId.ScrollMarginInlineEnd:
            case CssPropertyId.ScrollMarginInlineStart:
            case CssPropertyId.ScrollMarginLeft:
            case CssPropertyId.ScrollMarginRight:
            case CssPropertyId.ScrollMarginTop:
                return side switch
                {
                    CssLogicalSide.BlockEnd => CssPropertyId.ScrollMarginBlockEnd,
                    CssLogicalSide.BlockStart => CssPropertyId.ScrollMarginBlockStart,
                    CssLogicalSide.Bottom => CssPropertyId.ScrollMarginBottom,
                    CssLogicalSide.InlineEnd => CssPropertyId.ScrollMarginInlineEnd,
                    CssLogicalSide.InlineStart => CssPropertyId.ScrollMarginInlineStart,
                    CssLogicalSide.Left => CssPropertyId.ScrollMarginLeft,
                    CssLogicalSide.Right => CssPropertyId.ScrollMarginRight,
                    CssLogicalSide.Top => CssPropertyId.ScrollMarginTop,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.ScrollPaddingBlockEnd:
            case CssPropertyId.ScrollPaddingBlockStart:
            case CssPropertyId.ScrollPaddingBottom:
            case CssPropertyId.ScrollPaddingInlineEnd:
            case CssPropertyId.ScrollPaddingInlineStart:
            case CssPropertyId.ScrollPaddingLeft:
            case CssPropertyId.ScrollPaddingRight:
            case CssPropertyId.ScrollPaddingTop:
                return side switch
                {
                    CssLogicalSide.BlockEnd => CssPropertyId.ScrollPaddingBlockEnd,
                    CssLogicalSide.BlockStart => CssPropertyId.ScrollPaddingBlockStart,
                    CssLogicalSide.Bottom => CssPropertyId.ScrollPaddingBottom,
                    CssLogicalSide.InlineEnd => CssPropertyId.ScrollPaddingInlineEnd,
                    CssLogicalSide.InlineStart => CssPropertyId.ScrollPaddingInlineStart,
                    CssLogicalSide.Left => CssPropertyId.ScrollPaddingLeft,
                    CssLogicalSide.Right => CssPropertyId.ScrollPaddingRight,
                    CssLogicalSide.Top => CssPropertyId.ScrollPaddingTop,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            case CssPropertyId.BlockSize:
            case CssPropertyId.Height:
            case CssPropertyId.InlineSize:
            case CssPropertyId.Width:
                return side switch
                {
                    CssLogicalSide.Block => CssPropertyId.BlockSize,
                    CssLogicalSide.Horizontal => CssPropertyId.Width,
                    CssLogicalSide.Inline => CssPropertyId.InlineSize,
                    CssLogicalSide.Vertical => CssPropertyId.Height,
                    _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The group does not have such a side."),
                };
            default:
                throw new ArgumentOutOfRangeException(nameof(property), property, "The property has a different kind.");
        }
    }
}
