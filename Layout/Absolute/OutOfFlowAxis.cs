// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;

namespace Std.Html.Layout.Absolute;

// Finds the position of an absolute box in one of the two directions. The coordinates are those of the box itself.
internal struct OutOfFlowAxis
{
    // Which side of the box stays at its place if the size changes
    private StaticEdge _bias;

    // The side that counts if the box is larger than the space
    private StaticEdge? _safeBias;
    private StaticEdge? _defaultBias;
    private bool _hasDefaultOverflow;
    private LayoutUnit _availableSize;

    // The distances of the space for the box from the sides of its container
    public LayoutUnit Start { get; private set; }

    public LayoutUnit End { get; private set; }

    public bool HasAutoInset { get; private set; }

    // The size of the space for the box
    public readonly LayoutUnit Size => _availableSize - Start - End;

    // The insets are null for "auto". If both are, the static position counts.
    public static OutOfFlowAxis Create(
        LayoutUnit availableSize,
        LayoutUnit? insetStart,
        LayoutUnit? insetEnd,
        LayoutUnit staticOffset,
        StaticEdge staticEdge,
        BoxAlignment alignment,
        bool isInlineOfContainer,
        CssWritingDirection direction,
        CssWritingDirection containerDirection,
        bool isTable)
    {
        var axis = new OutOfFlowAxis
        {
            _availableSize = availableSize,
            HasAutoInset = insetStart is null || insetEnd is null,
        };
        var startSide = isInlineOfContainer
            ? LogicalSides.InlineStart
            : LogicalSides.BlockStart;
        var ownSide = containerDirection.ToLogical(startSide, direction);
        var isReversed = (ownSide & (LogicalSides.InlineEnd | LogicalSides.BlockEnd)) is not LogicalSides.None;
        var startBias = isReversed
            ? StaticEdge.End
            : StaticEdge.Start;
        StaticEdge? safeBias = alignment.Overflow is CssValueKeyword.Safe
            ? startBias
            : null;
        if (insetStart is null && insetEnd is null)
        {
            axis.SetStaticPosition(staticOffset, staticEdge);
            axis._safeBias = safeBias;
        }
        else
        {
            axis.Start = insetStart ?? LayoutUnit.Zero;
            axis.End = insetEnd ?? LayoutUnit.Zero;
            if (insetEnd is null)
            {
                axis._bias = StaticEdge.Start;
            }
            else if (insetStart is null)
            {
                axis._bias = StaticEdge.End;
            }
            else
            {
                axis._bias = FindBias(alignment, startBias, containerDirection.IsRightToLeft);
                axis._safeBias = safeBias;
                axis._defaultBias = startBias;
                axis._hasDefaultOverflow = alignment.Overflow is null && !alignment.IsNormal;
            }
        }

        if (axis.Size < LayoutUnit.Zero)
        {
            axis.Resize(axis._defaultBias ?? axis._bias, axis.Size);
        }

        if (isTable && axis.Size > availableSize)
        {
            axis.Resize(axis._defaultBias ?? axis._bias, axis.Size - availableSize);
        }

        return axis;
    }

    // Finds the margins and the distances of the box from the sides of its container.
    public readonly void Place(
        LayoutUnit size,
        LayoutUnit? marginStart,
        LayoutUnit? marginEnd,
        bool isStartDominant,
        bool isBlockOfContainer,
        out LayoutUnit offsetStart,
        out LayoutUnit offsetEnd)
    {
        var start = marginStart ?? LayoutUnit.Zero;
        var end = marginEnd ?? LayoutUnit.Zero;
        if (!HasAutoInset && (marginStart is null || marginEnd is null))
        {
            // Automatic margins share the free space.
            var freeSpace = Size - size - start - end;
            if (marginStart is null && marginEnd is null)
            {
                if (freeSpace > LayoutUnit.Zero || isBlockOfContainer)
                {
                    start = freeSpace / 2;
                    end = freeSpace - start;
                }
                else if (isStartDominant)
                {
                    end = freeSpace;
                }
                else
                {
                    start = freeSpace;
                }
            }
            else if (marginStart is null)
            {
                start = freeSpace;
            }
            else
            {
                end = freeSpace;
            }

            offsetStart = Start + start;
            offsetEnd = End + end;
            return;
        }

        var placed = this;
        placed.Align(start + size + end);
        offsetStart = placed.Start + start;
        offsetEnd = placed.End + end;
    }

    private static StaticEdge FindBias(BoxAlignment alignment, StaticEdge startBias, bool isContainerRightToLeft)
    {
        var endBias = startBias is StaticEdge.Start
            ? StaticEdge.End
            : StaticEdge.Start;
        switch (alignment.Position)
        {
            case CssValueKeyword.Start:
            case CssValueKeyword.FlowStart:
            case CssValueKeyword.Baseline:
            case CssValueKeyword.Stretch:
            case CssValueKeyword.Normal:
                return startBias;
            case CssValueKeyword.Center:
                return StaticEdge.Center;
            case CssValueKeyword.End:
            case CssValueKeyword.FlowEnd:
            case CssValueKeyword.Last:
                return endBias;
            case CssValueKeyword.SelfStart:
                return StaticEdge.Start;
            case CssValueKeyword.SelfEnd:
                return StaticEdge.End;
            case CssValueKeyword.Left:
                return isContainerRightToLeft
                    ? endBias
                    : startBias;
            case CssValueKeyword.Right:
                return isContainerRightToLeft
                    ? startBias
                    : endBias;
            default:
                throw new ArgumentOutOfRangeException(nameof(alignment), alignment.Position, "The position is not defined.");
        }
    }

    private void SetStaticPosition(LayoutUnit offset, StaticEdge edge)
    {
        _bias = edge;
        switch (edge)
        {
            case StaticEdge.Start:
                Start = offset;
                End = LayoutUnit.Zero;
                break;
            case StaticEdge.Center:
                var half = LayoutUnit.Min(offset, _availableSize - offset);
                Start = offset - half;
                End = _availableSize - offset - half;
                break;
            case StaticEdge.End:
                Start = LayoutUnit.Zero;
                End = _availableSize - offset;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(edge), edge, "The edge is not defined.");
        }
    }

    private void Resize(StaticEdge bias, LayoutUnit amount)
    {
        switch (bias)
        {
            case StaticEdge.Start:
                End += amount;
                break;
            case StaticEdge.Center:
                Start += amount / 2;
                End += amount / 2;
                break;
            case StaticEdge.End:
                Start += amount;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(bias), bias, "The side is not defined.");
        }
    }

    // Reduces the space to the size of the box.
    private void Align(LayoutUnit outerSize)
    {
        var originalStart = Start;
        var originalEnd = End;
        var freeSpace = Size - outerSize;
        var bias = _bias;
        var isSafe = _safeBias is not null && freeSpace < LayoutUnit.Zero;
        if (isSafe)
        {
            freeSpace = LayoutUnit.Zero;
            bias = _safeBias!.Value;
        }

        Resize(bias, freeSpace);
        if (!_hasDefaultOverflow || _defaultBias is null || isSafe)
        {
            return;
        }

        // A box that is too large leaves its space, but it stays in the container if possible.
        var fits = outerSize <= _availableSize - originalStart - originalEnd;
        var safeStart = fits
            ? originalStart
            : LayoutUnit.Min(originalStart, LayoutUnit.Zero);
        var safeEnd = fits
            ? originalEnd
            : LayoutUnit.Min(originalEnd, LayoutUnit.Zero);
        if (_defaultBias is StaticEdge.Start)
        {
            KeepEnd(safeEnd);
            KeepStart(safeStart);
        }
        else
        {
            KeepStart(safeStart);
            KeepEnd(safeEnd);
        }
    }

    private void KeepStart(LayoutUnit minimum)
    {
        if (Start < minimum)
        {
            End += Start - minimum;
            Start = minimum;
        }
    }

    private void KeepEnd(LayoutUnit minimum)
    {
        if (End < minimum)
        {
            Start += End - minimum;
            End = minimum;
        }
    }
}
