// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;

namespace HyperText.Style;

internal static class StyleProperties
{
    // Whether the style stores the property. It replaces the others by another property first. The
    // argument is not a shorthand.
    public static bool HasField(CssPropertyId property)
    {
        switch (property)
        {
            case CssPropertyId.WebkitBoxDecorationBreak:
            case CssPropertyId.WebkitLineBreak:
            case CssPropertyId.WebkitRubyPosition:
            case CssPropertyId.WebkitTextCombine:
            case CssPropertyId.WebkitTextOrientation:
            case CssPropertyId.WebkitWritingMode:
            case CssPropertyId.AppRegion:
            case CssPropertyId.BlockSize:
            case CssPropertyId.BorderBlockEndColor:
            case CssPropertyId.BorderBlockEndStyle:
            case CssPropertyId.BorderBlockEndWidth:
            case CssPropertyId.BorderBlockStartColor:
            case CssPropertyId.BorderBlockStartStyle:
            case CssPropertyId.BorderBlockStartWidth:
            case CssPropertyId.BorderEndEndRadius:
            case CssPropertyId.BorderEndStartRadius:
            case CssPropertyId.BorderInlineEndColor:
            case CssPropertyId.BorderInlineEndStyle:
            case CssPropertyId.BorderInlineEndWidth:
            case CssPropertyId.BorderInlineStartColor:
            case CssPropertyId.BorderInlineStartStyle:
            case CssPropertyId.BorderInlineStartWidth:
            case CssPropertyId.BorderStartEndRadius:
            case CssPropertyId.BorderStartStartRadius:
            case CssPropertyId.ContainIntrinsicBlockSize:
            case CssPropertyId.ContainIntrinsicInlineSize:
            case CssPropertyId.CornerEndEndShape:
            case CssPropertyId.CornerEndStartShape:
            case CssPropertyId.CornerStartEndShape:
            case CssPropertyId.CornerStartStartShape:
            case CssPropertyId.InlineSize:
            case CssPropertyId.InsetBlockEnd:
            case CssPropertyId.InsetBlockStart:
            case CssPropertyId.InsetInlineEnd:
            case CssPropertyId.InsetInlineStart:
            case CssPropertyId.MarginBlockEnd:
            case CssPropertyId.MarginBlockStart:
            case CssPropertyId.MarginInlineEnd:
            case CssPropertyId.MarginInlineStart:
            case CssPropertyId.MaxBlockSize:
            case CssPropertyId.MaxInlineSize:
            case CssPropertyId.MinBlockSize:
            case CssPropertyId.MinInlineSize:
            case CssPropertyId.OverflowBlock:
            case CssPropertyId.OverflowInline:
            case CssPropertyId.OverscrollBehaviorBlock:
            case CssPropertyId.OverscrollBehaviorInline:
            case CssPropertyId.PaddingBlockEnd:
            case CssPropertyId.PaddingBlockStart:
            case CssPropertyId.PaddingInlineEnd:
            case CssPropertyId.PaddingInlineStart:
            case CssPropertyId.ScrollMarginBlockEnd:
            case CssPropertyId.ScrollMarginBlockStart:
            case CssPropertyId.ScrollMarginInlineEnd:
            case CssPropertyId.ScrollMarginInlineStart:
            case CssPropertyId.ScrollPaddingBlockEnd:
            case CssPropertyId.ScrollPaddingBlockStart:
            case CssPropertyId.ScrollPaddingInlineEnd:
            case CssPropertyId.ScrollPaddingInlineStart:
                return false;
            default:
                return true;
        }
    }
}
