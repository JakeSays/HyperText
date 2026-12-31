// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Fragments;

// The property "position: relative", which moves a box after its layout.
internal static class RelativePositions
{
    public static LogicalOffset GetOffset(ComputedStyle style, CssWritingDirection direction, LogicalSize availableSize)
    {
        return style.IsRelative
            ? direction.ToLogical(ComputeInsets(style, direction.ToPhysical(availableSize))).StartOffset
            : default;
    }

    // How far a finished box moved in its container. A percentage relates to the content of the
    // container on all pages.
    public static PhysicalOffset FindPhysicalOffset(BoxFragment box, BoxFragment container)
    {
        if (!box.Style.IsRelative || container.Node is not LayoutBox containerBox)
        {
            return default;
        }

        // The page or column itself is not one of several fragments.
        var direction = container.Style.Direction;
        var size = container.GetSize(direction);
        if (!containerBox.GetParts().IsEmpty)
        {
            size.Block = containerBox.Style.LogicalHeight.HasAuto
                ? LayoutUnit.Indefinite
                : containerBox.GetTotalBlockSize(direction);
        }

        size = size.Shrink(direction.ToLogical(container.Borders + container.Padding + container.ScrollbarRoom));
        var insets = ComputeInsets(box.Style, direction.ToPhysical(size));
        return new PhysicalOffset(insets.Left, insets.Top);
    }

    // How far an inline element and those around it moved in their block. Percentages do not count,
    // because the size of the block is not known here.
    public static LogicalOffset FindInlineOffset(LayoutInline inline, CssWritingDirection direction)
    {
        var availableSize = new LogicalSize(LayoutUnit.Zero, LayoutUnit.Indefinite);
        var offset = default(LogicalOffset);
        for (var node = inline; node is not null; node = node.Parent as LayoutInline)
        {
            offset += GetOffset(node.Style, direction, availableSize);
        }

        return offset;
    }

    // The same for a part of a line, where positions always start on the left side.
    public static LogicalOffset GetLineOffset(ComputedStyle style, CssWritingDirection direction, LogicalSize availableSize)
    {
        var offset = GetOffset(style, direction, availableSize);
        if (direction.IsRightToLeft)
        {
            offset.Inline = -offset.Inline;
        }

        if (direction.HasFlippedLines)
        {
            offset.Block = -offset.Block;
        }

        return offset;
    }

    private static PhysicalStrut ComputeInsets(ComputedStyle style, PhysicalSize availableSize)
    {
        var left = Resolve(style.Box.Left, availableSize.Width);
        var right = Resolve(style.Box.Right, availableSize.Width);
        var top = Resolve(style.Box.Top, availableSize.Height);
        var bottom = Resolve(style.Box.Bottom, availableSize.Height);
        return new PhysicalStrut(
            top ?? -(bottom ?? LayoutUnit.Zero),
            right ?? -(left ?? LayoutUnit.Zero),
            bottom ?? -(top ?? LayoutUnit.Zero),
            left ?? -(right ?? LayoutUnit.Zero));
    }

    private static LayoutUnit? Resolve(StyleLength length, LayoutUnit size)
    {
        return length.IsAuto || (length.HasPercentage && size.IsIndefinite)
            ? null
            : length.ToLayoutUnit(size);
    }
}
