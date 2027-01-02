// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Lists;

// Places the markers of list items beside their first lines.
internal static class ListMarkers
{
    // The distance between the marker and the text
    private const int Padding = 7;

    // The size of a triangle, relative to the font
    private const double DisclosureSize = 0.66;

    // The width that a bullet needs in the marker
    public static LayoutUnit GetSymbolWidth(LayoutTree tree, LayoutText symbol)
    {
        if (symbol.Style.Font.FontSize == 0)
        {
            return LayoutUnit.Zero;
        }

        var ascent = tree.Fonts.GetMetrics(symbol.Style).Ascent.ToInteger();
        return symbol.IsTriangle
            ? GetDisclosureSize(symbol.Style)
            : LayoutUnit.FromPixels((((ascent * 2 / 3) + 1) / 2) + 2);
    }

    // The place of a bullet in its marker, for the painter
    public static LogicalRect GetSymbolRect(LayoutTree tree, LayoutText symbol)
    {
        var ascent = tree.Fonts.GetMetrics(symbol.Style).Ascent.ToInteger();
        if (symbol.IsTriangle)
        {
            var size = GetDisclosureSize(symbol.Style);
            var offset = new LogicalOffset(LayoutUnit.Zero, LayoutUnit.FromPixels(ascent) - size);
            return new LogicalRect(offset, new LogicalSize(size, size));
        }

        var width = LayoutUnit.FromPixels(((ascent * 2 / 3) + 1) / 2);
        var top = LayoutUnit.FromPixels(3 * (ascent - (ascent * 2 / 3)) / 2);
        return new LogicalRect(new LogicalOffset(LayoutUnit.FromPixels(1), top), new LogicalSize(width, width));
    }

    // The corners of the triangle beside a summary. It points to the content if this is visible,
    // and else to the end of the line.
    public static Vector2[] FindTriangle(LayoutText symbol, PaintRect rect)
    {
        var logicalSide = symbol.Kind is LayoutTextKind.OpenTriangle
            ? CssLogicalSide.BlockEnd
            : CssLogicalSide.InlineEnd;
        var side = symbol.Style.Direction.Resolve(logicalSide);
        Vector2[] points = side switch
        {
            CssLogicalSide.Left => [new(1, 0), new(0.14f, 0.5f), new(1, 1)],
            CssLogicalSide.Right => [new(0, 0), new(0.86f, 0.5f), new(0, 1)],
            CssLogicalSide.Top => [new(0, 0.93f), new(0.5f, 0.07f), new(1, 0.93f)],
            CssLogicalSide.Bottom => [new(0, 0.07f), new(0.5f, 0.93f), new(1, 0.07f)],
            _ => throw new ArgumentOutOfRangeException(nameof(symbol), side, "The side is not one of the screen."),
        };
        var size = new Vector2(rect.Width, rect.Height);
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = rect.TopLeft + (points[i] * size);
        }

        return points;
    }

    // The baseline of the content that the marker stands beside, or null if the content does not
    // have one.
    public static LayoutUnit? FindBaseline(Fragment content, CssWritingDirection direction)
    {
        if (content is LineFragment line)
        {
            // A line that only exists because of a floating box does not count.
            return line.IsEmpty && line.Next is not null
                ? null
                : line.Metrics.Ascent;
        }

        var box = (BoxFragment)content;
        return box.Style.Text.WritingMode == direction.WritingMode
            ? box.FirstBaseline
            : null;
    }

    public static LayoutResult Layout(LayoutListMarker marker, LayoutBlock item, ConstraintSpace itemSpace)
    {
        return AtomicInlines.Layout(marker, item, itemSpace, false);
    }

    // The start of the marker, from that of the list item. It is usually negative.
    public static LayoutUnit GetInlineOffset(LayoutListMarker marker, LayoutUnit size)
    {
        switch (marker.MarkerKind)
        {
            case ListMarkerKind.Text:
            case ListMarkerKind.Content:
                return -size;
            case ListMarkerKind.Image:
                return -size - LayoutUnit.FromPixels(Padding);
            case ListMarkerKind.Symbol:
                var ascent = marker.Tree.Fonts.GetMetrics(marker.Style).Ascent.ToInteger();
                return LayoutUnit.FromPixels(-(ascent * 2 / 3) - Padding - 1);
            case ListMarkerKind.Disclosure:
                return -GetDisclosureSize(marker.Style) - LayoutUnit.FromPixels(Padding + 1);
            default:
                throw new InvalidOperationException($"The kind {marker.MarkerKind} is not defined.");
        }
    }

    // Adds the marker, with its baseline on that of the content. If the marker is higher, the
    // content moves down, unless its place is fixed.
    public static void Add(
        LayoutListMarker marker,
        LayoutResult result,
        BoxStrut borderPadding,
        LogicalSize availableSize,
        LayoutUnit baseline,
        bool isContentFixed,
        ref LogicalOffset contentOffset,
        BoxFragmentBuilder builder)
    {
        var direction = builder.Direction;
        var size = result.Fragment.GetSize(direction);
        var metrics = AtomicInlines.GetMetrics(result.Box, direction, default, builder.Style.HasCentralBaseline);
        var offset = new LogicalOffset(GetInlineOffset(marker, size.Inline), contentOffset.Block);
        var distance = baseline - metrics.Ascent;
        if (distance >= LayoutUnit.Zero || isContentFixed)
        {
            offset.Block += distance;
        }
        else
        {
            contentOffset.Block -= distance;
        }

        offset.Inline += GetFloatDistance(marker, borderPadding, availableSize, offset.Block, builder);
        builder.AddResult(result, offset);
    }

    // A floating box at the start of the item pushes the marker away.
    private static LayoutUnit GetFloatDistance(
        LayoutListMarker marker,
        BoxStrut borderPadding,
        LogicalSize availableSize,
        LayoutUnit blockOffset,
        BoxFragmentBuilder builder)
    {
        if (builder.BlockOffset is not { } itemOffset)
        {
            return LayoutUnit.Zero;
        }

        var isRightToLeft = marker.Style.Direction.IsRightToLeft;
        var origin = new FlowOffset(builder.LineOffset + borderPadding.InlineStart, itemOffset + blockOffset);
        var opportunity = builder.Space.ExclusionSpace.FindOpportunity(origin, availableSize.Inline, isRightToLeft, LayoutUnit.Zero).Rect;
        var distance = isRightToLeft
            ? origin.Line + availableSize.Inline - opportunity.LineEnd
            : opportunity.LineStart - origin.Line;
        return distance.ClampNegativeToZero();
    }

    private static LayoutUnit GetDisclosureSize(ComputedStyle style)
    {
        return LayoutUnit.FromPixels((float)(style.Font.FontSize * DisclosureSize));
    }
}
