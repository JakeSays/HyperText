// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css.Properties;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Fragments;

// The property "position: relative", which moves a box after its layout.
internal static class RelativePositions
{
    public static LogicalOffset GetOffset(ComputedStyle style, CssWritingDirection direction, LogicalSize availableSize)
    {
        return style.IsRelative
            ? direction.ToLogical(ComputeInsets(style, direction.ToPhysical(availableSize))).StartOffset
            : default;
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
