// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Blocks;

// Finds the position of the content in a box that is higher than its content.
internal static class ContentAlignments
{
    public static ContentAlignment FindForBlock(LayoutBlock box)
    {
        if (box.Traits is { Alignment: { } fieldAlignment })
        {
            return fieldAlignment;
        }

        return box.Style.Box.Display.Inside is CssValueKeyword.Flow or CssValueKeyword.FlowRoot
            ? Find(box.Style, false)
            : ContentAlignment.Start;
    }

    // Moves the content after the height of the box became known. The size is that of the content
    // with borders and paddings.
    public static void Align(BoxFragmentBuilder builder, LayoutUnit contentSize)
    {
        var alignment = FindForBlock((LayoutBlock)builder.Box!);
        Move(builder, alignment, builder.Size.Block - contentSize);
    }

    // The same for a table cell, whose content can also be beside that of other cells.
    public static void AlignTableCell(BoxFragmentBuilder builder, LayoutUnit contentSize)
    {
        var alignment = FindForTableCell(builder.Style);
        if (alignment is not ContentAlignment.Baseline)
        {
            Move(builder, alignment, builder.Size.Block - contentSize);
            return;
        }

        if (builder.FirstBaseline is null || builder.Box!.Containment.HasFlag(Containment.Layout))
        {
            var baseline = contentSize - builder.Edges.BlockEnd;
            builder.FirstBaseline = baseline;
            builder.LastBaseline = baseline;
        }

        if (builder.Children.Count > 0 && builder.Space.TableCell!.AlignmentBaseline is { } rowBaseline)
        {
            builder.MoveChildren(new LogicalOffset(LayoutUnit.Zero, rowBaseline - builder.FirstBaseline.Value));
        }
    }

    // In a table cell, the property "vertical-align" also counts.
    public static ContentAlignment FindForTableCell(ComputedStyle style)
    {
        return Find(style, true);
    }

    private static void Move(BoxFragmentBuilder builder, ContentAlignment alignment, LayoutUnit freeSpace)
    {
        var distance = alignment switch
        {
            ContentAlignment.Start or ContentAlignment.Baseline => LayoutUnit.Zero,
            ContentAlignment.SafeCenter => freeSpace.ClampNegativeToZero() / 2,
            ContentAlignment.UnsafeCenter => freeSpace / 2,
            ContentAlignment.SafeEnd => freeSpace.ClampNegativeToZero(),
            ContentAlignment.UnsafeEnd => freeSpace,
            _ => throw new ArgumentOutOfRangeException(nameof(alignment), alignment, "The alignment is not defined."),
        };
        builder.MoveChildren(new LogicalOffset(LayoutUnit.Zero, distance));
    }

    private static ContentAlignment Find(ComputedStyle style, bool isTableCell)
    {
        var alignment = BoxAlignment.Create(style.Flex.AlignContent);
        var isSafe = alignment.Overflow is not CssValueKeyword.Unsafe;
        switch (alignment.Position)
        {
            case CssValueKeyword.Normal:
            case CssValueKeyword.Auto:
                return isTableCell
                    ? FindVerticalAlignment(style.Box.VerticalAlign)
                    : ContentAlignment.Start;
            case CssValueKeyword.Baseline:
                return ContentAlignment.Baseline;
            case CssValueKeyword.Last:
                return ContentAlignment.SafeEnd;
            case CssValueKeyword.Start:
            case CssValueKeyword.FlowStart:
            case CssValueKeyword.Left:
            case CssValueKeyword.Right:
            case CssValueKeyword.SpaceBetween:
            case CssValueKeyword.Stretch:
                return ContentAlignment.Start;
            case CssValueKeyword.SpaceAround:
            case CssValueKeyword.SpaceEvenly:
                return ContentAlignment.SafeCenter;
            case CssValueKeyword.Center:
                return isSafe
                    ? ContentAlignment.SafeCenter
                    : ContentAlignment.UnsafeCenter;
            case CssValueKeyword.End:
            case CssValueKeyword.FlowEnd:
                return isSafe
                    ? ContentAlignment.SafeEnd
                    : ContentAlignment.UnsafeEnd;
            default:
                throw new InvalidOperationException($"The position '{alignment.Position}' is not defined.");
        }
    }

    private static ContentAlignment FindVerticalAlignment(StyleLength alignment)
    {
        if (!alignment.IsKeyword)
        {
            return ContentAlignment.Baseline;
        }

        return alignment.Keyword switch
        {
            CssValueKeyword.Top => ContentAlignment.Start,
            CssValueKeyword.Middle => ContentAlignment.SafeCenter,
            CssValueKeyword.Bottom => ContentAlignment.SafeEnd,
            CssValueKeyword.Baseline or
            CssValueKeyword.Sub or
            CssValueKeyword.Super or
            CssValueKeyword.TextTop or
            CssValueKeyword.TextBottom or
            CssValueKeyword.WebkitBaselineMiddle => ContentAlignment.Baseline,
            _ => throw new InvalidOperationException($"The alignment '{alignment.Keyword}' is not defined."),
        };
    }
}
