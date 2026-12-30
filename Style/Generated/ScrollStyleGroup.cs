// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class ScrollStyleGroup
{
    public CssValueKeyword OverflowAnchor { get; set; }

    public CssValue OverflowClipMargin { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword OverscrollBehaviorX { get; set; }

    public CssValueKeyword OverscrollBehaviorY { get; set; }

    public CssValueKeyword ScrollAxisLock { get; set; }

    public CssValueKeyword ScrollBehavior { get; set; }

    public CssValueKeyword ScrollInitialTarget { get; set; }

    public float ScrollMarginBottom { get; set; }

    public float ScrollMarginLeft { get; set; }

    public float ScrollMarginRight { get; set; }

    public float ScrollMarginTop { get; set; }

    public CssValue ScrollMarkerGroup { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleLength ScrollPaddingBottom { get; set; }

    public StyleLength ScrollPaddingLeft { get; set; }

    public StyleLength ScrollPaddingRight { get; set; }

    public StyleLength ScrollPaddingTop { get; set; }

    public CssValue ScrollSnapAlign { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ScrollSnapStop { get; set; }

    public CssValue ScrollSnapType { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ScrollTargetGroup { get; set; }

    public CssValue ScrollTimelineAxis { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ScrollTimelineName { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ScrollbarGutter { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ScrollbarWidth { get; set; }

    public ScrollStyleGroup Clone()
    {
        return (ScrollStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(ScrollStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (OverflowAnchor != other.OverflowAnchor
            || !CssValue.AreEqual(OverflowClipMargin, other.OverflowClipMargin)
            || !CssValue.AreEqual(ScrollbarGutter, other.ScrollbarGutter)
            || ScrollbarWidth != other.ScrollbarWidth)
        {
            return StyleChange.Layout;
        }

        if (OverscrollBehaviorX != other.OverscrollBehaviorX
            || OverscrollBehaviorY != other.OverscrollBehaviorY
            || ScrollAxisLock != other.ScrollAxisLock
            || ScrollBehavior != other.ScrollBehavior
            || ScrollInitialTarget != other.ScrollInitialTarget
            || ScrollMarginBottom != other.ScrollMarginBottom
            || ScrollMarginLeft != other.ScrollMarginLeft
            || ScrollMarginRight != other.ScrollMarginRight
            || ScrollMarginTop != other.ScrollMarginTop
            || !CssValue.AreEqual(ScrollMarkerGroup, other.ScrollMarkerGroup)
            || ScrollPaddingBottom != other.ScrollPaddingBottom
            || ScrollPaddingLeft != other.ScrollPaddingLeft
            || ScrollPaddingRight != other.ScrollPaddingRight
            || ScrollPaddingTop != other.ScrollPaddingTop
            || !CssValue.AreEqual(ScrollSnapAlign, other.ScrollSnapAlign)
            || ScrollSnapStop != other.ScrollSnapStop
            || !CssValue.AreEqual(ScrollSnapType, other.ScrollSnapType)
            || ScrollTargetGroup != other.ScrollTargetGroup
            || !CssValue.AreEqual(ScrollTimelineAxis, other.ScrollTimelineAxis)
            || !CssValue.AreEqual(ScrollTimelineName, other.ScrollTimelineName))
        {
            return StyleChange.Invisible;
        }

        return StyleChange.None;
    }
}
