// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Fragmentation;

// Divides a box into its fragments: what is left of the page at the start of its layout, and where
// the box ends on the page.
internal static class BoxBreaks
{
    // Whether the box can break here, or has already done so.
    public static bool IsInvolved(ConstraintSpace space, BlockBreakToken? token)
    {
        return space.Fragmentainer is not null || token is { IsBreakInside: true };
    }

    // The height of the page. For the children of a box with "box-decoration-break: clone", the
    // edges of the box do not count. The result is indefinite if the height is not known yet.
    public static LayoutUnit GetCapacity(BoxFragmentBuilder builder, bool isForChildren)
    {
        if (builder.Space.Fragmentainer is not { HasKnownSize: true } fragmentainer)
        {
            return LayoutUnit.Indefinite;
        }

        // Every page has to contain at least one pixel. Otherwise the number of pages would not
        // have a limit.
        var minimum = LayoutUnit.FromPixels(1);
        var size = fragmentainer.BlockSize;
        var clonesEndEdge = builder.Breaks is { ClonesEndEdge: true };
        if (isForChildren && ClonesEdges(builder))
        {
            size -= builder.ContentEdges.BlockStart;
            if (clonesEndEdge)
            {
                size -= builder.ContentEdges.BlockEnd;
            }
        }
        else if (!isForChildren && clonesEndEdge)
        {
            minimum += builder.ContentEdges.BlockSum;
        }

        return LayoutUnit.Max(size, minimum);
    }

    // The distance of the box from the start of the page
    public static LayoutUnit GetOffset(BoxFragmentBuilder builder, bool isForChildren)
    {
        if (builder.Space.Fragmentainer is not { } fragmentainer)
        {
            return LayoutUnit.Zero;
        }

        var hasEdge = isForChildren && ClonesEdges(builder) && builder.Breaks?.PreviousToken is not { IsAtBlockEnd: true };
        return hasEdge
            ? fragmentainer.Offset - builder.ContentEdges.BlockStart
            : fragmentainer.Offset;
    }

    // The height of the page below the start of the box
    public static LayoutUnit GetSpaceLeft(BoxFragmentBuilder builder, bool isForChildren)
    {
        return builder.Space.Fragmentainer is { HasKnownSize: true }
            ? (GetCapacity(builder, isForChildren) - GetOffset(builder, isForChildren)).ClampNegativeToZero()
            : LayoutUnit.Indefinite;
    }

    // The distance of the formatting context from the start of the page
    public static LayoutUnit GetContextOffset(BoxFragmentBuilder builder)
    {
        return GetOffset(builder, true) - builder.Space.ExpectedBlockOffset;
    }

    // Prepares the layout of the next fragment of a box.
    public static void Start(BoxFragmentBuilder builder)
    {
        var breaks = builder.Breaks!;
        var space = builder.Space;
        var token = breaks.PreviousToken;
        if (token is { IsBreakBefore: false })
        {
            breaks.SequenceNumber = token.SequenceNumber + 1;
            breaks.IsFirstForBox = false;
        }

        var clonesStartEdge = ClonesStartEdge(builder);
        if (clonesStartEdge && token is { IsBreakInside: true })
        {
            // The height of the box includes the edges of all fragments.
            var edges = builder.TotalBorderPadding;
            edges.BlockStart *= breaks.SequenceNumber + 1;
            edges.BlockEnd *= breaks.SequenceNumber + 1;
            builder.TotalBorderPadding = edges;
        }

        if (space.Fragmentainer is { HasKnownSize: true } fragmentainer && !space.IsAnonymous)
        {
            var requiresContent = fragmentainer.RequiresContentBeforeBreaking;
            var clonesEndEdge = clonesStartEdge;
            if (FitsOnPage(builder))
            {
                breaks.IsKnownToFit = true;
                clonesEndEdge = false;
                requiresContent |= breaks.MustStay;
            }

            if (clonesEndEdge)
            {
                breaks.ClonesEndEdge = true;
                breaks.KeepsEndEdge = true;
            }

            breaks.RequiresContentBeforeBreaking = requiresContent;
        }

        // The captions of a table are before its border, so the layout of the table does this
        // itself.
        if (token is { IsBreakInside: true } && !clonesStartEdge && builder.Box is not LayoutTable)
        {
            builder.ClearStartEdge();
        }

        if (space.Fragmentainer is { HasKnownSize: false })
        {
            // No column can end within a border or padding.
            breaks.ReportUnbreakableSize(builder.ContentEdges.BlockStart);
            breaks.ReportUnbreakableSize(builder.ContentEdges.BlockEnd);
        }
    }

    // Whether the end of the box, with its border and padding, belongs to this fragment.
    public static bool HasEndEdge(BoxFragmentBuilder builder)
    {
        if (builder.Breaks is not { } breaks)
        {
            return true;
        }

        if (breaks.PreviousToken is { IsAtBlockEnd: true })
        {
            return false;
        }

        if (!breaks.HasContentLeft || breaks.IsKnownToFit || breaks.ClonesEndEdge)
        {
            return true;
        }

        return !builder.Space.IsNewFormattingContext && !breaks.HasInflowBreakInside;
    }

    // Ends the fragment. The size of the builder is that of all fragments together before this, and
    // that of this one afterward.
    public static BreakStatus Finish(BoxFragmentBuilder builder)
    {
        var breaks = builder.Breaks!;
        var space = builder.Space;
        var spaceLeft = GetSpaceLeft(builder, false);
        var token = breaks.PreviousToken;
        var consumedSize = token is { IsBreakBefore: false }
            ? token.ConsumedBlockSize
            : LayoutUnit.Zero;
        var isPastEnd = token is { IsAtBlockEnd: true };

        // The fragments so far always count up to the end of their page, so the rest can be
        // negative.
        var desiredSize = (builder.Size.Block - consumedSize).ClampNegativeToZero();
        var intrinsicSize = builder.IntrinsicBlockSize;
        var endEdge = builder.ContentEdges.BlockEnd;

        // The page can end before the border and padding at the end, if at least something of the
        // box is before the break.
        var canBreakBeforeEndEdge = !breaks.KeepsEndEdge && (desiredSize > endEdge || token is { MonolithicOverflow.IsZero: false });
        var removableEdge = canBreakBeforeEndEdge
            ? endEdge
            : LayoutUnit.Zero;
        if (!spaceLeft.IsIndefinite)
        {
            // Content that cannot break makes the page higher for this box.
            spaceLeft = LayoutUnit.Max(spaceLeft, intrinsicSize - removableEdge);
        }

        var finalSize = desiredSize;
        breaks.DidBreakSelf |= breaks.HasSpanner;
        if (isPastEnd)
        {
            finalSize = LayoutUnit.Zero;
        }
        else if (breaks.HasSpanner)
        {
            // The box continues after the element with "column-span: all", even if it does not have
            // any more content.
            finalSize = (LayoutUnit.Min(finalSize, intrinsicSize) - endEdge).ClampNegativeToZero();
        }
        else if (!spaceLeft.IsIndefinite && desiredSize > spaceLeft)
        {
            var limitedSize = LayoutUnit.Max(spaceLeft, intrinsicSize - removableEdge);
            builder.IntrinsicBlockSize = limitedSize;
            finalSize = LayoutUnit.Min(desiredSize - removableEdge, limitedSize);
            breaks.DidBreakSelf |= finalSize < desiredSize;
        }

        breaks.HasStartEdge = consumedSize.IsZero || (ClonesEdges(builder) && !isPastEnd);
        breaks.HasEndEdge = !(breaks.DidBreakSelf && !breaks.ClonesEndEdge) && !isPastEnd;
        breaks.ConsumedBlockSize = consumedSize + finalSize;
        builder.Size = new LogicalSize(builder.Size.Inline, finalSize);
        if (space.Fragmentainer is null)
        {
            return BreakStatus.Continue;
        }

        var isBrokenByChild = breaks.HasInflowBreakInside || (space.IsNewFormattingContext && builder.ExclusionSpace.HasBreak);
        if (spaceLeft.IsIndefinite || breaks.HasSpanner)
        {
            // Only a break in the style or the element with "column-span: all" can have ended the
            // layout.
            breaks.IsAtBlockEnd |= !isBrokenByChild || isPastEnd;
            return BreakStatus.Continue;
        }

        ReserveRemainingOverflow(builder, finalSize);
        if (breaks.HasContentLeft)
        {
            return FinishWithContentLeft(builder, consumedSize, desiredSize, finalSize, spaceLeft, isPastEnd, isBrokenByChild);
        }

        if (desiredSize > spaceLeft)
        {
            return FinishTooHighBox(builder, consumedSize, desiredSize, intrinsicSize, spaceLeft);
        }

        breaks.IsAtBlockEnd = true;
        return BreakStatus.Continue;
    }

    // Ends a page or column. Its height does not depend on its content, except for the first layout
    // of columns.
    public static void FinishPage(BoxFragmentBuilder builder)
    {
        var breaks = builder.Breaks!;
        var page = builder.Space.Fragmentainer!;
        var consumedSize = breaks.PreviousToken?.ConsumedBlockSize ?? LayoutUnit.Zero;
        if (page.HasKnownSize && page.BlockSize != LayoutUnit.Maximum)
        {
            breaks.ConsumedBlockSize = consumedSize + GetCapacity(builder, false);
            builder.Size = new LogicalSize(builder.Size.Inline, page.BlockSize);
            ReserveRemainingOverflow(builder, LayoutUnit.Zero);
        }
        else
        {
            breaks.ConsumedBlockSize = consumedSize + builder.Size.Block;
        }
    }

    private static bool ClonesEdges(BoxFragmentBuilder builder)
    {
        return builder.Style.Border.BoxDecorationBreak is CssValueKeyword.Clone;
    }

    private static bool ClonesStartEdge(BoxFragmentBuilder builder)
    {
        if (!ClonesEdges(builder))
        {
            return false;
        }

        if (builder.Breaks!.PreviousToken is not { } token)
        {
            return true;
        }

        var isCovered = !token.MonolithicOverflow.IsZero && GetSpaceLeft(builder, false) < builder.ContentEdges.BlockSum;
        return !isCovered && !token.IsAtBlockEnd;
    }

    // Whether the rest of the box is certainly not higher than the rest of the page, for example
    // because of its property "height".
    private static bool FitsOnPage(BoxFragmentBuilder builder)
    {
        if (builder.Box is LayoutTable || builder.InitialSize.Inline.IsIndefinite)
        {
            return false;
        }

        var largestSize = BoxSizes.ComputeBlockSize(
            builder.Space,
            builder.Box!,
            builder.TotalBorderPadding,
            LayoutUnit.Maximum,
            builder.InitialSize.Inline);
        if (largestSize == LayoutUnit.Maximum)
        {
            return false;
        }

        var consumedSize = builder.Breaks!.PreviousToken?.ConsumedBlockSize ?? LayoutUnit.Zero;
        return largestSize - consumedSize <= GetSpaceLeft(builder, false);
    }

    // Content that cannot break can hang over several pages.
    private static void ReserveRemainingOverflow(BoxFragmentBuilder builder, LayoutUnit finalSize)
    {
        if (finalSize.IsZero && builder.Breaks!.PreviousToken is { MonolithicOverflow.IsZero: false } token)
        {
            var overflow = token.MonolithicOverflow - GetCapacity(builder, false);
            if (overflow > LayoutUnit.Zero)
            {
                builder.Breaks.ReserveMonolithicOverflow(overflow);
            }
        }
    }

    // A child needs the next page. Nevertheless, the box itself can end here.
    private static BreakStatus FinishWithContentLeft(
        BoxFragmentBuilder builder,
        LayoutUnit consumedSize,
        LayoutUnit desiredSize,
        LayoutUnit finalSize,
        LayoutUnit spaceLeft,
        bool isPastEnd,
        bool isBrokenByChild)
    {
        var breaks = builder.Breaks!;
        if (isPastEnd)
        {
            breaks.IsAtBlockEnd = true;
        }
        else if (desiredSize <= spaceLeft && (!isBrokenByChild || breaks.IsKnownToFit))
        {
            if (builder.Box is { HidesBlockOverflow: true })
            {
                return BreakStatus.DisablesFragmentation;
            }

            breaks.IsAtBlockEnd = true;
        }

        if (breaks.IsAtBlockEnd)
        {
            // The content continues at the start of the next page, although the box ends before the
            // end of this one.
            breaks.ConsumedBlockSize = consumedSize + LayoutUnit.Max(finalSize, spaceLeft);
        }
        else if (!breaks.ClonesEndEdge)
        {
            breaks.HasEndEdge = false;
        }

        return BreakStatus.Continue;
    }

    // Every child fits, but the box does not.
    private static BreakStatus FinishTooHighBox(
        BoxFragmentBuilder builder,
        LayoutUnit consumedSize,
        LayoutUnit desiredSize,
        LayoutUnit intrinsicSize,
        LayoutUnit spaceLeft)
    {
        var breaks = builder.Breaks!;
        if (consumedSize.IsZero && spaceLeft < builder.BorderPadding.BlockStart)
        {
            breaks.LimitAppeal(BreakAppeal.LastResort);
        }

        if (builder.Space.Fragmentainer is { Kind: FragmentainerKind.Column })
        {
            breaks.ReportShortage(desiredSize - spaceLeft);
        }

        if (desiredSize <= intrinsicSize)
        {
            // Nothing is between the last child and the end of the box, so this is not a good
            // place.
            if (breaks.EarlyBreak is not null)
            {
                return BreakStatus.NeedsEarlierBreak;
            }

            breaks.LimitAppeal(BreakAppeal.LastResort);
        }

        return BreakStatus.Continue;
    }
}
