// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Sizing;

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
        return containerDirection.ToLogical(ComputePhysicalMargins(style, new PhysicalSize(percentageBase, percentageBase)));
    }

    // The margins in the direction of the box itself
    public static BoxStrut ComputeOwnMargins(ConstraintSpace space, ComputedStyle style)
    {
        return space.PaperEdges is { } edges
            ? AdjustForPaper(style.Direction.ToLogical(ComputePhysicalMargins(style, GetPaperPercentageSize(space))), style, edges)
            : ComputeMargins(space, style, style.Direction);
    }

    // Percentages can relate to another size for the margins at the top and at the bottom.
    public static PhysicalStrut ComputePhysicalMargins(ComputedStyle style, PhysicalSize percentageSize)
    {
        return new PhysicalStrut(
            style.Edge.MarginTop.ToLayoutUnit(percentageSize.Height),
            style.Edge.MarginRight.ToLayoutUnit(percentageSize.Width),
            style.Edge.MarginBottom.ToLayoutUnit(percentageSize.Height),
            style.Edge.MarginLeft.ToLayoutUnit(percentageSize.Width));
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
        // The borders of the cells replace the padding if they are also the borders of the table.
        var hasSharedBorders = style.Box.Display.Inside is CssValueKeyword.Table
            && style.List.BorderCollapse is CssValueKeyword.Collapse;
        if (space.PaperEdges is not null)
        {
            return ComputePadding(style, GetPaperPercentageSize(space));
        }

        return space.IsAnonymous || hasSharedBorders
            ? default
            : ComputePadding(style, space.MarginPercentageBase);
    }

    public static BoxStrut ComputePadding(ComputedStyle style, LayoutUnit percentageBase)
    {
        return ComputePadding(style, new PhysicalSize(percentageBase, percentageBase));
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

    private static BoxStrut ComputePadding(ComputedStyle style, PhysicalSize percentageSize)
    {
        var padding = new PhysicalStrut(
            style.Edge.PaddingTop.ToLayoutUnit(percentageSize.Height),
            style.Edge.PaddingRight.ToLayoutUnit(percentageSize.Width),
            style.Edge.PaddingBottom.ToLayoutUnit(percentageSize.Height),
            style.Edge.PaddingLeft.ToLayoutUnit(percentageSize.Width));
        return style.Direction.ToLogical(padding);
    }

    // On a page, percentages of a margin relate to the size of the paper in the same direction.
    private static PhysicalSize GetPaperPercentageSize(ConstraintSpace space)
    {
        return space.Direction.ToPhysical(space.PercentageSize.ClampIndefiniteToZero());
    }

    // The property "page-margin-safety" keeps the content away from the edge that the printer
    // cannot print on.
    private static BoxStrut AdjustForPaper(BoxStrut margins, ComputedStyle style, PaperEdges edges)
    {
        var safety = style.Column.PageMarginSafety;
        if (safety is CssValueKeyword.None)
        {
            return margins;
        }

        if (edges.Sides.HasFlag(LogicalSides.InlineStart) && !style.GetMarginInlineStart(style).IsAuto)
        {
            margins.InlineStart = AdjustForPaper(margins.InlineStart, safety, edges);
        }

        if (edges.Sides.HasFlag(LogicalSides.InlineEnd) && !style.GetMarginInlineEnd(style).IsAuto)
        {
            margins.InlineEnd = AdjustForPaper(margins.InlineEnd, safety, edges);
        }

        if (edges.Sides.HasFlag(LogicalSides.BlockStart) && !style.GetMarginBlockStart(style).IsAuto)
        {
            margins.BlockStart = AdjustForPaper(margins.BlockStart, safety, edges);
        }

        if (edges.Sides.HasFlag(LogicalSides.BlockEnd) && !style.GetMarginBlockEnd(style).IsAuto)
        {
            margins.BlockEnd = AdjustForPaper(margins.BlockEnd, safety, edges);
        }

        return margins;
    }

    private static LayoutUnit AdjustForPaper(LayoutUnit margin, CssValueKeyword safety, PaperEdges edges)
    {
        return safety switch
        {
            CssValueKeyword.Clamp => LayoutUnit.Max(margin, edges.UnprintableMargin),
            CssValueKeyword.Add => margin + edges.UnprintableMargin,
            _ => throw new ArgumentOutOfRangeException(nameof(safety), safety, "The value is not defined."),
        };
    }
}
