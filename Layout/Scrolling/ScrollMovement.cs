using System;
using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Snapping;

namespace HyperText.Layout.Scrolling;

// Finds the scroll positions that make something in boxes with scroll bars visible.
internal sealed class ScrollMovement
{
    private readonly ScrollPlacement _horizontalPlacement;
    private readonly ScrollPlacement _verticalPlacement;

    // How much around the area should be visible as well, if there is enough room
    private readonly LayoutUnit _margin;

    // The boxes that have to move, from the inside to the outside
    public List<ScrollStep> Steps { get; } = [];

    // The place on the page after the movement
    public PhysicalRect Area { get; private set; }

    // The area is the current place on the page.
    public ScrollMovement(PhysicalRect area, ScrollPlacement horizontalPlacement, ScrollPlacement verticalPlacement, LayoutUnit margin)
    {
        Area = area;
        _horizontalPlacement = horizontalPlacement;
        _verticalPlacement = verticalPlacement;
        _margin = margin;
    }

    // Moves all boxes around a node, which is the innermost box around the area. The last box is
    // the outermost one that moves, or null for all of them.
    public void MoveAll(PageScrollers scrollers, LayoutNode? node, LayoutBox? lastBox = null)
    {
        for (var container = scrollers.FindAround(node); container is not null; container = scrollers.FindOuter(container))
        {
            Move(container);
            if (container.Box == lastBox)
            {
                return;
            }
        }
    }

    private void Move(ScrollContainer container)
    {
        var state = container.State;
        var visibleArea = state.PreferredArea.Move(container.Offset);
        var distance = new PhysicalOffset(
            FindDistance(AxisRange.Create(Area, true), AxisRange.Create(visibleArea, true), _horizontalPlacement),
            FindDistance(AxisRange.Create(Area, false), AxisRange.Create(visibleArea, false), _verticalPlacement));
        var position = state.Limit(state.Position + distance);
        position = new PhysicalOffset(
            LayoutUnit.FromPixels(position.Left.ToNearestInteger()),
            LayoutUnit.FromPixels(position.Top.ToNearestInteger()));
        var targets = default(SnapTargets);
        if (position != state.Position && state.Snaps?.Find(new EndSnapStrategy(position, true, true)) is { } result)
        {
            position = result.Position ?? position;
            targets = result.Targets;
        }

        if (position != state.Position)
        {
            Steps.Add(new ScrollStep(container.Box, position, targets));
            Area = Area.Move(state.Position - position);
        }
    }

    // How far an area has to move until it is at the right place in the visible part
    private LayoutUnit FindDistance(AxisRange area, AxisRange visibleArea, ScrollPlacement placement)
    {
        return placement switch
        {
            ScrollPlacement.Nearest => FindShortestDistance(area, visibleArea),
            ScrollPlacement.Start => area.Start - visibleArea.Start,
            ScrollPlacement.Center => (area.Start + area.End - visibleArea.Start - visibleArea.End) / 2,
            ScrollPlacement.End => area.End - visibleArea.End,
            _ => throw new InvalidOperationException($"The placement {placement} is not defined."),
        };
    }

    // If the area is too large, its start matters.
    private LayoutUnit FindShortestDistance(AxisRange area, AxisRange visibleArea)
    {
        var margin = LayoutUnit.Min(_margin, ((visibleArea.Length - area.Length) / 2).ClampNegativeToZero());
        var start = area.Start - margin;
        var end = area.End + margin;
        if (start < visibleArea.Start)
        {
            return start - visibleArea.Start;
        }

        return end > visibleArea.End
            ? LayoutUnit.Min(end - visibleArea.End, start - visibleArea.Start)
            : LayoutUnit.Zero;
    }
}
