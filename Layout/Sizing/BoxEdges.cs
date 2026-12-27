// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Sizing;

// Margins, borders and paddings.
internal static class BoxEdges
{
    // The margins of a box in the direction of its container. Automatic margins are zero.
    public static BoxStrut ComputeMargins(ConstraintSpace space, ComputedStyle style, CssWritingDirection containerDirection)
    {
        return space.IsAnonymous
            ? default
            : ComputeMargins(style, space.MarginPercentageBase, containerDirection);
    }

    public static BoxStrut ComputeMargins(ComputedStyle style, LayoutUnit percentageBase, CssWritingDirection containerDirection)
    {
        var margins = new PhysicalStrut(
            style.Edge.MarginTop.ToLayoutUnit(percentageBase),
            style.Edge.MarginRight.ToLayoutUnit(percentageBase),
            style.Edge.MarginBottom.ToLayoutUnit(percentageBase),
            style.Edge.MarginLeft.ToLayoutUnit(percentageBase));
        return containerDirection.ToLogical(margins);
    }

    // The margins in the direction of the box itself
    public static BoxStrut ComputeOwnMargins(ConstraintSpace space, ComputedStyle style)
    {
        return ComputeMargins(space, style, style.Direction);
    }

    public static BoxStrut ComputeBorders(ConstraintSpace space, LayoutBox box)
    {
        if (space.IsAnonymous || box.Kind is LayoutBoxKind.TableSection or LayoutBoxKind.TableRow)
        {
            return default;
        }

        if (space.TableCell is { } cell)
        {
            return cell.Borders;
        }

        return box is LayoutTable table
            ? table.Borders.TableBorder
            : ComputeBorders(box.Style);
    }

    public static BoxStrut ComputeBorders(ComputedStyle style)
    {
        return style.Direction.ToLogical(style.Borders);
    }

    public static BoxStrut ComputePadding(ConstraintSpace space, ComputedStyle style)
    {
        // The borders of the cells take the place of the padding if they are also the borders of the table.
        var hasSharedBorders = style.Box.Display.Inside is CssValueKeyword.Table
            && style.List.BorderCollapse is CssValueKeyword.Collapse;
        return space.IsAnonymous || hasSharedBorders
            ? default
            : ComputePadding(style, space.MarginPercentageBase);
    }

    public static BoxStrut ComputePadding(ComputedStyle style, LayoutUnit percentageBase)
    {
        var padding = new PhysicalStrut(
            style.Edge.PaddingTop.ToLayoutUnit(percentageBase),
            style.Edge.PaddingRight.ToLayoutUnit(percentageBase),
            style.Edge.PaddingBottom.ToLayoutUnit(percentageBase),
            style.Edge.PaddingLeft.ToLayoutUnit(percentageBase));
        return style.Direction.ToLogical(padding);
    }

    // Distributes the free space beside a box to its automatic margins.
    public static BoxStrut ResolveAutoMargins(
        BoxStrut margins,
        ComputedStyle style,
        ComputedStyle containerStyle,
        LayoutUnit availableSize,
        LayoutUnit size)
    {
        var freeSpace = availableSize - size - margins.InlineSum;
        var isStartAuto = style.GetMarginInlineStart(containerStyle).IsAuto;
        var isEndAuto = style.GetMarginInlineEnd(containerStyle).IsAuto;
        if (isStartAuto)
        {
            var start = isEndAuto
                ? freeSpace / 2
                : freeSpace;
            margins.InlineStart = start.ClampNegativeToZero();
        }

        if (isEndAuto)
        {
            margins.InlineEnd = availableSize - size - margins.InlineStart;
        }

        return margins;
    }

    // The distance of a line from the left side of its block, for the property "text-align".
    public static LayoutUnit GetLineOffset(CssValueKeyword textAlign, bool isRightToLeft, LayoutUnit freeSpace)
    {
        switch (textAlign)
        {
            case CssValueKeyword.Start:
            case CssValueKeyword.Justify:
                textAlign = isRightToLeft
                    ? CssValueKeyword.Right
                    : CssValueKeyword.Left;
                break;
            case CssValueKeyword.End:
                textAlign = isRightToLeft
                    ? CssValueKeyword.Left
                    : CssValueKeyword.Right;
                break;
        }

        // A line that is too long always overflows at its end.
        switch (textAlign)
        {
            case CssValueKeyword.Left:
            case CssValueKeyword.WebkitLeft:
                return isRightToLeft
                    ? freeSpace.ClampPositiveToZero()
                    : LayoutUnit.Zero;
            case CssValueKeyword.Right:
            case CssValueKeyword.WebkitRight:
                return isRightToLeft
                    ? freeSpace
                    : freeSpace.ClampNegativeToZero();
            case CssValueKeyword.Center:
            case CssValueKeyword.WebkitCenter:
                return isRightToLeft && freeSpace <= LayoutUnit.Zero
                    ? freeSpace
                    : (freeSpace / 2).ClampNegativeToZero();
            default:
                throw new ArgumentOutOfRangeException(nameof(textAlign), textAlign, "The alignment is not defined.");
        }
    }
}
