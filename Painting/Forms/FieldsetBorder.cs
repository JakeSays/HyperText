// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Forms;

// The border of a "fieldset" element, which is interrupted by the title. If the title is higher, the border is in its middle.
internal readonly struct FieldsetBorder
{
    // The area of the element, except for the part of the title that is outside of the border
    public PhysicalRect Rect { get; }

    // The place of the title, where the border is not visible. It is empty if the title is missing.
    public PhysicalRect Gap { get; }

    private FieldsetBorder(PhysicalRect rect, PhysicalRect gap)
    {
        Rect = rect;
        Gap = gap;
    }

    public static FieldsetBorder Create(BoxFragment fieldset, PhysicalOffset offset)
    {
        var rect = new PhysicalRect(offset, fieldset.Size);
        if (fieldset.Node is not LayoutFieldset { Legend: { } legend } || FindLegend(fieldset, legend) is not { } link)
        {
            return new FieldsetBorder(rect, default);
        }

        var direction = fieldset.Style.Direction;
        var legendRect = direction.ToLogical(new PhysicalRect(link.Offset, link.Fragment.Size), fieldset.Size);
        var borderSize = direction.ToLogical(fieldset.Borders).BlockStart;
        var gapSize = LayoutUnit.Max(legendRect.Size.Block, borderSize);
        var excess = (legendRect.Size.Block - borderSize).ClampNegativeToZero() / 2;
        var size = direction.ToLogical(fieldset.Size);
        var borderRect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, excess), new LogicalSize(size.Inline, size.Block - excess));

        // A relative position moves the title, but not the gap.
        var relativeOffset = RelativePositions.GetOffset(legend.Style, direction, size.Shrink(direction.ToLogical(fieldset.Borders + fieldset.Padding)));
        var gapOffset = new LogicalOffset(legendRect.Offset.Inline - relativeOffset.Inline, LayoutUnit.Zero);
        var gap = new LogicalRect(gapOffset, new LogicalSize(legendRect.Size.Inline, gapSize));
        return new FieldsetBorder(direction.ToPhysical(borderRect, fieldset.Size).Move(offset), direction.ToPhysical(gap, fieldset.Size).Move(offset));
    }

    private static FragmentLink? FindLegend(BoxFragment fieldset, LayoutBox legend)
    {
        foreach (var link in fieldset.Children)
        {
            if (link.Fragment.Node == legend)
            {
                return link;
            }
        }

        return null;
    }
}
