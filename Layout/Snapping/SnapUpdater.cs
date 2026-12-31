using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Style.Values;

namespace HyperText.Layout.Snapping;

// Moves the content of a box to the right place after a layout, if its style defines areas at which
// it stops, or an element that is visible first.
internal static class SnapUpdater
{
    // The inside of the property "scroll-padding"
    public static PhysicalRect FindPreferredArea(LayoutBox box, PhysicalRect visibleArea)
    {
        var style = box.Style.Scroll;
        var edges = new PhysicalStrut(
            Resolve(style.ScrollPaddingTop, visibleArea.Size.Height),
            Resolve(style.ScrollPaddingRight, visibleArea.Size.Width),
            Resolve(style.ScrollPaddingBottom, visibleArea.Size.Height),
            Resolve(style.ScrollPaddingLeft, visibleArea.Size.Width));
        return visibleArea.Shrink(edges);
    }

    // The state is that of a box with the last position, and the result can have another one. The
    // content of a "fieldset" element does not have its property "scroll-snap-type", so nothing
    // stops there.
    public static ScrollState Update(BoxFragment fragment, ScrollState state)
    {
        var box = (LayoutBox)fragment.Node;
        var positions = box.Tree.ScrollPositions;
        var type = SnapType.Create(box.Style);
        var isAtStart = box.Tree.HasInitialTargets && !positions.HasScrolled(box);
        if (type.IsNone && !isAtStart)
        {
            return state;
        }

        var collector = new SnapAreaCollector(fragment, !type.IsNone);
        var position = isAtStart && collector.InitialTarget is not null
            ? FindInitialPosition(fragment, collector, state)
            : state.Position;
        if (type.IsNone)
        {
            return new ScrollState(state, position, null);
        }

        var previous = positions.FindSnaps(box);
        var snaps = new SnapContainer(
            type,
            state.PreferredArea,
            state.Minimum,
            state.Maximum,
            box.Style.Direction.IsHorizontal,
            collector.CreateAreas(),
            default);
        snaps = new SnapContainer(snaps, previous?.Targets ?? default);
        var isUnchanged = previous is not null && previous.HasSameAreas(snaps) && position == state.Position;
        if (isUnchanged || snaps.Areas.IsEmpty)
        {
            return new ScrollState(state, position, snaps);
        }

        var result = snaps.Find(new EndSnapStrategy(position));
        return new ScrollState(state, result.Position ?? position, new SnapContainer(snaps, result.Targets));
    }

    private static LayoutUnit Resolve(StyleLength padding, LayoutUnit length)
    {
        return padding.IsAuto
            ? LayoutUnit.Zero
            : padding.ToLayoutUnit(length);
    }

    // The first element with "scroll-initial-target" is visible until the user scrolls. Its
    // property "scroll-snap-align" decides where, but with the physical directions, as in Chrome.
    private static PhysicalOffset FindInitialPosition(BoxFragment fragment, SnapAreaCollector collector, ScrollState state)
    {
        var align = collector.InitialTarget!.Style.Scroll.ScrollSnapAlign as CssPairValue;
        return new PhysicalOffset(FindPosition(true, align?.Second), FindPosition(false, align?.First));

        LayoutUnit FindPosition(bool isHorizontal, CssValue? value)
        {
            var target = AxisRange.Create(collector.InitialTargetRect, isHorizontal);
            var area = AxisRange.Create(state.PreferredArea, isHorizontal);
            var usualAlignment = fragment.Style.Direction.IsReversed(isHorizontal)
                ? CssValueKeyword.End
                : CssValueKeyword.Start;
            var alignment = value is CssKeywordValue { Keyword: not CssValueKeyword.None and var keyword }
                ? keyword
                : usualAlignment;
            var position = alignment switch
            {
                CssValueKeyword.Start => target.Start - area.Start,
                CssValueKeyword.Center => (target.Start + target.End - area.Start - area.End) / 2,
                CssValueKeyword.End => target.End - area.End,
                _ => throw new InvalidOperationException($"The alignment {alignment} is not defined."),
            };
            return LayoutUnit.FromPixels(position.ToNearestInteger());
        }
    }
}
