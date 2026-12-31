// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Fragmentation;

// Decides whether the page ends before or inside of a child, or at an earlier place. Lines do not
// have a box, so the child is null for them.
internal static class ChildBreaks
{
    // The height that has to fit on the page, with everything that hangs over the end of the child
    public static LayoutUnit GetBlockSize(LayoutResult result, CssWritingDirection direction)
    {
        if (result.Breaks is { BlockSize.IsIndefinite: false } breaks)
        {
            return breaks.BlockSize;
        }

        // Annotations are not a part of the height of a line, but they must not cross the end of
        // the page.
        var size = result.Fragment.GetSize(direction).Block
            - (result.EndTrim ?? LayoutUnit.Zero)
            + result.AnnotationOffset
            + result.AnnotationOverflow;
        return result.Fragment is BoxFragment { Node.IsFloating: true } box
            ? size + BoxEdges.ComputeMargins(result.Space, box.Style, direction).BlockSum
            : size;
    }

    // The space for a child that can break on the same pages. The offset is that of the child from
    // the start of its container. The last argument is true if the child is in the same formatting
    // context.
    public static FragmentainerSpace? CreateSpace(BoxFragmentBuilder builder, LayoutBox? child, LayoutUnit offset, bool isInSameContext = false)
    {
        if (builder.Space.Fragmentainer is not { } parent || child is { IsMonolithic: true })
        {
            return null;
        }

        var breaks = builder.Breaks!;
        var traits = FragmentainerTraits.None;
        if (breaks.RequiresContentBeforeBreaking)
        {
            traits |= FragmentainerTraits.RequiresContentBeforeBreaking;
        }

        var style = builder.Box is LayoutBlock block
            ? block.ContentStyle
            : builder.Style;
        if (BreakValues.IsAvoided(parent, style.Column.BreakInside))
        {
            traits |= FragmentainerTraits.IsInsideBreakAvoid;
        }

        if (parent.AllowsSpanners && isInSameContext)
        {
            traits |= FragmentainerTraits.AllowsSpanners;
            if (parent.Traits.HasFlag(FragmentainerTraits.IsPastBreak) || breaks.HasChildBreak)
            {
                traits |= FragmentainerTraits.IsPastBreak;
            }
        }

        return parent.CreateForChild(child, BoxBreaks.GetCapacity(builder, true), BoxBreaks.GetOffset(builder, true) + offset, traits);
    }

    // The value that decides about a break between the children so far and this one
    public static CssValueKeyword FindBreakBetween(LayoutBox? child, LayoutResult result, BoxFragmentBuilder builder)
    {
        var breaks = builder.Breaks!;
        var firstValue = result.Breaks?.BreakBefore ?? CssValueKeyword.Auto;
        if (child is null)
        {
            return BreakValues.Join(breaks.PreviousBreakAfter, firstValue);
        }

        if (result is { Status: LayoutStatus.Success, Box.Part.IsFirst: false })
        {
            // The child already has a fragment on an earlier page.
            return CssValueKeyword.Auto;
        }

        var value = BreakValues.Join(breaks.PreviousBreakAfter, BreakValues.Join(child.Style.Column.BreakBefore, firstValue));
        var fragmentainer = builder.Space.Fragmentainer;

        // The page of a header gets the name of the document below it.
        var isBelowHeader = child is { IsDocumentElement: true, Tree.Header: not null };
        var canChangePage = fragmentainer is { Kind: FragmentainerKind.Page }
            && !isBelowHeader
            && result.Status is LayoutStatus.Success
            && !BreakValues.IsForced(fragmentainer, value);
        return canChangePage && FindPageName(child, result, builder) != (breaks.PageName ?? fragmentainer!.PageName)
            ? CssValueKeyword.Page
            : value;
    }

    // Moves the values of the first and the last child to their container.
    public static void PropagateValues(LayoutBox child, LayoutResult result, BoxFragmentBuilder builder)
    {
        var breaks = builder.Breaks!;
        var style = child.Style.Column;
        breaks.SetInitialBreakBefore(BreakValues.Join(result.Breaks?.BreakBefore ?? FindInnerValue(child, true), style.BreakBefore));
        breaks.PreviousBreakAfter = BreakValues.Join(result.Breaks?.BreakAfter ?? FindInnerValue(child, false), style.BreakAfter);
        breaks.SetPageName(FindPageName(child, result, builder));
    }

    // The value of the first or the last child for the box around it. This is only for boxes that
    // are not on a page yet, such as those in the first layout of a grid item. The result of all
    // other layouts already contains it.
    private static CssValueKeyword FindInnerValue(LayoutBox box, bool isBefore)
    {
        var value = CssValueKeyword.Auto;
        var current = box;
        while (!current.IsMonolithic)
        {
            var next = isBefore
                ? current.Children.Find(IsInFlow)
                : current.Children.FindLast(IsInFlow);
            if (next is not LayoutBox { IsInlineLevel: false } child)
            {
                break;
            }

            var ownValue = isBefore
                ? child.Style.Column.BreakBefore
                : child.Style.Column.BreakAfter;
            value = BreakValues.Join(ownValue, value);
            current = child;
        }

        return value;
    }

    private static bool IsInFlow(LayoutNode node)
    {
        return !node.IsFloatingOrAbsolute;
    }

    public static BreakAppeal GetAppealBefore(LayoutBox? child, LayoutResult result, BoxFragmentBuilder builder, bool hasSeparation)
    {
        var page = builder.Space.Fragmentainer;
        var appeal = BreakAppeal.Perfect;
        if (!hasSeparation && result.Status is LayoutStatus.Success)
        {
            // The first child is always the wrong place, because its container would be empty.
            if (!CanBreakAtStart(page, result, builder.Breaks))
            {
                return BreakAppeal.LastResort;
            }

            appeal = page!.MinimumAppeal;
        }

        return appeal > BreakAppeal.ViolatingBreakAvoid && BreakValues.IsAvoided(page, FindBreakBetween(child, result, builder))
            ? BreakAppeal.ViolatingBreakAvoid
            : appeal;
    }

    // The appeal of the break in a child. If the child did not break, the other appeal is that of a
    // break that it could have.
    public static BreakAppeal GetAppealInside(FragmentainerSpace? page, LayoutResult result, BreakAppeal? possibleAppeal = null)
    {
        if (result.Breaks is not { } breaks)
        {
            return BreakAppeal.Perfect;
        }

        if (breaks.HasForcedBreak)
        {
            return BreakAppeal.Perfect;
        }

        var hasBreak = possibleAppeal is not null || result.FindBlockToken() is { IsBreakInside: true };
        var appeal = possibleAppeal ?? breaks.Appeal;
        var isAvoided = hasBreak && BreakValues.IsAvoided(page, result.Fragment.Style.Column.BreakInside);
        return isAvoided && appeal > BreakAppeal.ViolatingBreakAvoid
            ? BreakAppeal.ViolatingBreakAvoid
            : appeal;
    }

    // Whether something of the container stays on this page if the next child moves to another one.
    public static bool SeparatesNextChild(LayoutResult result, ConstraintSpace space, BreakToken? childToken)
    {
        return result.Fragment is BoxFragment
            ? childToken is not BlockBreakToken { IsAtBlockEnd: true }
            : !result.Fragment.GetSize(space.Direction).Block.IsZero;
    }

    // Lets the child stay, breaks before it, or finds out that an earlier place is better. The
    // offset is that of the child on the page.
    public static BreakStatus BreakBeforeIfNecessary(
        LayoutBox child,
        LayoutResult result,
        BoxFragmentBuilder builder,
        LayoutUnit offset,
        bool hasSeparation,
        bool isRowItem = false)
    {
        // All items of a row break together.
        if (hasSeparation && !isRowItem && BreakValues.IsForced(builder.Space.Fragmentainer, FindBreakBetween(child, result, builder)))
        {
            BreakBefore(child, result, builder, offset, BreakAppeal.Perfect, true);
            return BreakStatus.BrokeBefore;
        }

        var appeal = GetAppealBefore(child, result, builder, hasSeparation);
        if (MovePast(child, result, builder, offset, appeal, isRowItem))
        {
            return BreakStatus.Continue;
        }

        return BreakSoftly(child, result, builder, offset, appeal)
            ? BreakStatus.BrokeBefore
            : BreakStatus.NeedsEarlierBreak;
    }

    // Whether the child can stay where it is. Then, the place before it can still turn out to be
    // the best one.
    public static bool MovePast(
        LayoutBox? child,
        LayoutResult result,
        BoxFragmentBuilder builder,
        LayoutUnit offset,
        BreakAppeal appealBefore,
        bool isRowItem = false)
    {
        if (result.Status is not LayoutStatus.Success)
        {
            // Only "<br clear=...>" does this, because the floating box continues on the next page.
            return false;
        }

        if (HasStarted(result))
        {
            return true;
        }

        if (child is not null && builder.ExclusionSpace.NeedsClearancePastPage(child.Style.GetClearSides(builder.Space.Direction.IsRightToLeft)))
        {
            return false;
        }

        var breaks = builder.Breaks!;
        var space = builder.Space;
        var page = space.Fragmentainer!;
        if (!page.HasKnownSize && MustNotBreak(page, result))
        {
            breaks.ReportUnbreakableSize(GetUnbreakableSize(result, space.Direction, offset));
        }

        var movesPast = MovePast(result, page, space.Direction, BoxBreaks.GetCapacity(builder, true), offset, appealBefore, breaks);
        if (movesPast && child is not null && !isRowItem)
        {
            UpdateEarlyBreak(child, result, builder, appealBefore);
        }

        return movesPast;
    }

    // The same for a box of which the container does not collect anything, such as a floating one.
    // The caller has to know that the box did not start on an earlier page.
    public static bool MovePast(
        LayoutResult result,
        FragmentainerSpace page,
        CssWritingDirection direction,
        LayoutUnit capacity,
        LayoutUnit offset,
        BreakAppeal appealBefore,
        BreakBuilder? breaks = null)
    {
        if (!page.HasKnownSize)
        {
            return true;
        }

        var token = result.FindBlockToken();
        var spaceLeft = capacity - offset;
        if (spaceLeft < LayoutUnit.Zero)
        {
            return false;
        }

        if (spaceLeft.IsZero && token is { IsBreakInside: true, IsAtBlockEnd: false } && result.Breaks is not { SpannerPath: not null })
        {
            // Nothing of the child would be on this page.
            return false;
        }

        // A break at the start of the page would lead to an endless number of empty pages.
        var mustStay = spaceLeft >= capacity && !CanBreakAtStart(page, result, breaks);
        var blockSize = GetBlockSize(result, direction);
        if (blockSize > spaceLeft)
        {
            if (!mustStay && (appealBefore is not BreakAppeal.LastResort || breaks is not { RequiresContentBeforeBreaking: true }))
            {
                return false;
            }

            breaks?.IsBlockSizeClamped |= !mustStay;
            if (page.Kind is FragmentainerKind.Column)
            {
                breaks?.ReportShortage(FindShortage(result, direction, capacity, offset));
            }

            return true;
        }

        if (mustStay)
        {
            return true;
        }

        var appealInside = GetAppealInside(page, result);
        if (token is not { IsBreakInside: true } && appealInside is BreakAppeal.Perfect)
        {
            return true;
        }

        // The child broke. This is only acceptable if every other place is worse.
        return appealInside >= appealBefore && (breaks?.EarlyBreak is not { } earlyBreak || appealInside >= earlyBreak.Appeal);
    }

    // Breaks before the child, unless an earlier place is better. The size is only necessary if the
    // result is missing.
    public static bool BreakSoftly(
        LayoutBox? child,
        LayoutResult? result,
        BoxFragmentBuilder builder,
        LayoutUnit offset,
        BreakAppeal appealBefore,
        LayoutUnit? blockSize = null)
    {
        if (builder.Breaks!.EarlyBreak is { } earlyBreak && earlyBreak.Appeal > appealBefore)
        {
            ReportShortage(result, builder, offset, blockSize);
            return false;
        }

        BreakBefore(child, result, builder, offset, appealBefore, false, blockSize);
        return true;
    }

    public static void BreakBefore(
        LayoutBox? child,
        LayoutResult? result,
        BoxFragmentBuilder builder,
        LayoutUnit offset,
        BreakAppeal appeal,
        bool isForced,
        LayoutUnit? blockSize = null)
    {
        ReportShortage(result, builder, offset, blockSize);
        if (!isForced && child is not null && result is { Status: LayoutStatus.Success })
        {
            PropagateValues(child, result, builder);
        }

        AddBreakBefore(child, builder, appeal, isForced);
    }

    // Lets the child start on the next page.
    public static void AddBreakBefore(LayoutBox? child, BoxFragmentBuilder builder, BreakAppeal? appeal, bool isForced)
    {
        var breaks = builder.Breaks!;
        if (isForced)
        {
            breaks.SetForcedBreak();
        }
        else if (appeal is not null)
        {
            breaks.LimitAppeal(appeal.Value);
        }

        breaks.HasInflowBreakInside |= child is not { IsFloatingOrAbsolute: true };
        if (child is not null)
        {
            breaks.ChildTokens.Add(BlockBreakToken.CreateBreakBefore(child, isForced));
            return;
        }

        // If this fragment does not have any lines, the next one starts where this one started.
        breaks.NextLine ??= breaks.PreviousToken?.ChildTokens is [.., LineContinuation line]
            ? line
            : new LineContinuation(default, builder.Style, false, false);
    }

    // Reports to the container how much higher its columns had to be so that the child fits. Pages
    // do not need this.
    public static void ReportShortage(LayoutResult? result, BoxFragmentBuilder builder, LayoutUnit offset, LayoutUnit? blockSize = null)
    {
        if (builder.Space.Fragmentainer is { Kind: FragmentainerKind.Column, HasKnownSize: true })
        {
            builder.Breaks!.ReportShortage(FindShortage(result, builder.Space.Direction, BoxBreaks.GetCapacity(builder, true), offset, blockSize));
        }
    }

    // The height that is missing for a box or line, or null if this is not known. The offset is
    // that on the page.
    public static LayoutUnit? FindShortage(
        LayoutResult? result,
        CssWritingDirection direction,
        LayoutUnit capacity,
        LayoutUnit offset,
        LayoutUnit? blockSize = null)
    {
        if (blockSize is { } size)
        {
            return offset + size - capacity;
        }

        // If something in the box did not fit, the layout did not get to its end.
        if (result!.SpaceShortage is { } innerShortage)
        {
            return innerShortage;
        }

        return result.Status is LayoutStatus.Success
            ? offset + GetBlockSize(result, direction) - capacity
            : null;
    }

    // Whether columns should be at least as high as the box or line.
    public static bool MustNotBreak(FragmentainerSpace page, LayoutResult result)
    {
        return result.Fragment is not BoxFragment box
            || box.Node is LayoutBox { IsMonolithic: true }
            || box.Part is { IsMonolithic: true }
            || BreakValues.IsAvoided(page, box.Style.Column.BreakInside);
    }

    // The height of such a box. What is above the start of the column does not count.
    public static LayoutUnit GetUnbreakableSize(LayoutResult result, CssWritingDirection direction, LayoutUnit offset)
    {
        return GetBlockSize(result, direction) + LayoutUnit.Min(offset, LayoutUnit.Zero);
    }

    // Once a box has started, each page contains a part of it, even an empty one.
    public static bool HasStarted(LayoutResult result)
    {
        return result.Fragment is BoxFragment { Part.IsFirst: false };
    }

    // Whether even the first content of a page can move to the next one. This is only useful for
    // columns in other columns or on paper: the next page can have more room for them.
    public static bool CanBreakAtStart(FragmentainerSpace? page, BreakBuilder? breaks)
    {
        return page is { MinimumAppeal: not BreakAppeal.LastResort } && breaks is { PreviousToken.IsBreakInside: true };
    }

    private static bool CanBreakAtStart(FragmentainerSpace? page, LayoutResult result, BreakBuilder? breaks)
    {
        return CanBreakAtStart(page, breaks)
            && result.Status is LayoutStatus.Success
            && !HasStarted(result);
    }

    private static string? FindPageName(LayoutBox child, LayoutResult result, BoxFragmentBuilder builder)
    {
        return result.Breaks?.PageName ?? BreakValues.FindPageName(child.Style) ?? builder.Space.Fragmentainer?.PageName;
    }

    // Remembers the place in the child or before it, if it is at least as good as the best one so
    // far.
    private static void UpdateEarlyBreak(LayoutBox child, LayoutResult result, BoxFragmentBuilder builder, BreakAppeal appealBefore)
    {
        var breaks = builder.Breaks!;
        var appealInside = BreakAppeal.LastResort;
        if (result.Breaks?.EarlyBreak is { } inside)
        {
            appealInside = GetAppealInside(builder.Space.Fragmentainer, result, inside.Appeal);
            if (breaks.EarlyBreak is not { } current || current.Appeal <= inside.Appeal)
            {
                breaks.EarlyBreak = new EarlyBreak(child, appealInside, inside);
            }
        }

        if (appealBefore > appealInside && (breaks.EarlyBreak is not { } best || best.Appeal <= appealBefore))
        {
            breaks.EarlyBreak = new EarlyBreak(child, appealBefore);
        }
    }
}
