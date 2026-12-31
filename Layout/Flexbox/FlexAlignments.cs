// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Flexbox;

// Finds the places of items in a line, and of lines in a flexbox.
internal static class FlexAlignments
{
    // The distance of the first item from the start. The free space is negative if the items do not
    // fit.
    public static LayoutUnit GetStartOffset(BoxAlignment alignment, LayoutUnit freeSpace, int count, bool isReversed)
    {
        var reversedStart = isReversed
            ? freeSpace
            : LayoutUnit.Zero;
        switch (alignment.Position)
        {
            case CssValueKeyword.SpaceBetween:
                return freeSpace > LayoutUnit.Zero && count > 1
                    ? LayoutUnit.Zero
                    : reversedStart;
            case CssValueKeyword.SpaceAround:
                return freeSpace > LayoutUnit.Zero && count > 0
                    ? freeSpace / (2 * count)
                    : (freeSpace / 2).ClampNegativeToZero();
            case CssValueKeyword.SpaceEvenly:
                return freeSpace > LayoutUnit.Zero && count > 0
                    ? freeSpace / (count + 1)
                    : (freeSpace / 2).ClampNegativeToZero();
            case CssValueKeyword.Stretch:
                return reversedStart;
            default:
                break;
        }

        if (freeSpace <= LayoutUnit.Zero && alignment.Overflow is CssValueKeyword.Safe)
        {
            return LayoutUnit.Zero;
        }

        switch (alignment.Position)
        {
            case CssValueKeyword.Center:
                return freeSpace / 2;
            case CssValueKeyword.Start:
                return LayoutUnit.Zero;
            case CssValueKeyword.End:
                return freeSpace;
            case CssValueKeyword.FlowEnd:
                return isReversed
                    ? LayoutUnit.Zero
                    : freeSpace;
            case CssValueKeyword.FlowStart:
            case CssValueKeyword.Normal:
            case CssValueKeyword.Baseline:
            case CssValueKeyword.Last:
                return reversedStart;
            default:
                throw new ArgumentException($"The position '{alignment.Position}' is not defined.", nameof(alignment));
        }
    }

    // The additional space between two items
    public static SizeDiffuser GetSpaceBetween(BoxAlignment alignment, LayoutUnit freeSpace, int count)
    {
        if (freeSpace <= LayoutUnit.Zero || count <= 1)
        {
            return new SizeDiffuser();
        }

        return alignment.Position switch
        {
            CssValueKeyword.SpaceBetween => new SizeDiffuser(freeSpace, count - 1),
            CssValueKeyword.SpaceEvenly => new SizeDiffuser(freeSpace, count + 1),
            CssValueKeyword.SpaceAround => new SizeDiffuser(freeSpace, count),
            _ => new SizeDiffuser(),
        };
    }

    // Which side of an absolute box is at its static position along the line.
    public static StaticEdge FindMainEdge(BoxAlignment alignment, bool isReversed)
    {
        return alignment.Position switch
        {
            CssValueKeyword.FlowEnd => isReversed
                ? StaticEdge.Start
                : StaticEdge.End,
            CssValueKeyword.Center or CssValueKeyword.SpaceAround or CssValueKeyword.SpaceEvenly => StaticEdge.Center,
            CssValueKeyword.Start => StaticEdge.Start,
            CssValueKeyword.End => StaticEdge.End,
            _ => isReversed
                ? StaticEdge.End
                : StaticEdge.Start,
        };
    }

    // The same across the line. The reversal of the lines is already in all words except "stretch".
    public static StaticEdge FindCrossEdge(CssValueKeyword alignment, bool isWrapReversed)
    {
        return alignment switch
        {
            CssValueKeyword.Stretch when isWrapReversed => StaticEdge.End,
            CssValueKeyword.FlowEnd or CssValueKeyword.Last => StaticEdge.End,
            CssValueKeyword.Center => StaticEdge.Center,
            _ => StaticEdge.Start,
        };
    }
}
