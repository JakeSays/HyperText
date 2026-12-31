// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Columns;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Fragmentation;

// Collects what the layout of a box finds out about breaks. The layout for the screen does not
// create this object.
internal sealed class BreakBuilder
{
    // Where the previous fragment of the box ended, or null if this is the first one
    public BlockBreakToken? PreviousToken { get; }

    // The children that continue after the break
    public List<BreakToken> ChildTokens { get; } = [];

    // Where the next line starts, or null after the last one
    public LineContinuation? NextLine { get; set; }

    // What only the layout of a certain kind of box needs after the break
    public object? Data { get; set; }

    // The best place for a break so far
    public EarlyBreak? EarlyBreak { get; set; }

    public BreakAppeal Appeal { get; private set; } = BreakAppeal.Perfect;

    public bool IsFirstForBox { get; set; } = true;

    public bool IsMonolithic { get; set; }

    // Whether the rest of the box certainly fits on the page, because its height does not depend on
    // its content.
    public bool IsKnownToFit { get; set; }

    public bool RequiresContentBeforeBreaking { get; set; }

    // Whether every fragment has its own border and padding at the end, because of
    // "box-decoration-break: clone".
    public bool ClonesEndEdge { get; set; }

    // Whether the page cannot end between the content and the padding of the box.
    public bool KeepsEndEdge { get; set; }

    // Whether the box is too high for the page, whatever its content is.
    public bool DidBreakSelf { get; set; }

    // Whether a child in the normal flow continues on the next page.
    public bool HasInflowBreakInside { get; set; }

    public bool HasForcedBreak { get; private set; }

    public bool HasSeenAllChildren { get; set; }

    // Whether content remains that does not have a token.
    public bool HasMoreChildren { get; set; }

    public bool IsAtBlockEnd { get; set; }

    public bool IsBlockSizeClamped { get; set; }

    public bool IsTruncated { get; set; }

    // The height with everything that hangs over the end of the box
    public LayoutUnit BlockSizeForFragmentation { get; set; }

    // The height of all fragments including this one
    public LayoutUnit ConsumedBlockSize { get; set; }

    public LayoutUnit MonolithicOverflow { get; private set; }

    public int SequenceNumber { get; set; }

    // The value of "break-before" from the first child
    public CssValueKeyword? InitialBreakBefore { get; private set; }

    // The value of "break-after" from the last child so far
    public CssValueKeyword PreviousBreakAfter { get; set; } = CssValueKeyword.Auto;

    public string? PageName { get; private set; }

    // The number of lines that are not empty
    public int LineCount { get; set; }

    public bool HasStartEdge { get; set; } = true;

    public bool HasEndEdge { get; set; } = true;

    // The smallest height that was missing for the next piece of content, or null if everything
    // fits. Columns become higher by it.
    public LayoutUnit? SpaceShortage { get; private set; }

    // The height of the highest piece that must not break. The first layout of columns finds it.
    public LayoutUnit UnbreakableSize { get; private set; }

    // The way to the element with "column-span: all" that ended the layout, or null
    public SpannerPath? SpannerPath { get; private set; }

    // Whether such an element ended the layout. If the path is null, its layout has to wait for the
    // content before it.
    public bool HasSpanner { get; private set; }

    // Whether nothing is between this element and the one before it.
    public bool IsEmptyBeforeSpanner { get; set; }

    // Whether an element with "column-span: all" is in the box. Then, nothing after the box can be
    // beside its content.
    public bool StaysInFlow { get; set; }

    // Whether the box has a fixed height that fits. Then it stays on the page, together with its
    // first content.
    public bool MustStay => IsKnownToFit && IsFirstForBox;

    // Whether anything in the box needs the next page.
    public bool HasContentLeft => HasChildBreak || NextLine is not null || !MonolithicOverflow.IsZero || HasMoreChildren;

    public bool NeedsToken => DidBreakSelf || HasContentLeft;

    public bool HasChildBreak => ChildTokens.Exists(static token => token is not BlockBreakToken { IsRepeated: true });

    public BreakBuilder(BreakInput input)
    {
        PreviousToken = input.Token;
        PageName = input.PageName;
        StaysInFlow = input.SpannerPath is not null;
        ReportShortage(input.SpaceShortage);
    }

    public void LimitAppeal(BreakAppeal appeal)
    {
        if (appeal < Appeal)
        {
            Appeal = appeal;
        }
    }

    public void SetForcedBreak()
    {
        HasForcedBreak = true;
    }

    public void AddToken(BreakToken token, bool isInParallelFlow = false)
    {
        ChildTokens.Add(token);
        HasInflowBreakInside |= !isInParallelFlow;
    }

    public void ReserveMonolithicOverflow(LayoutUnit overflow)
    {
        MonolithicOverflow = LayoutUnit.Max(MonolithicOverflow, overflow);
    }

    public void ReportShortage(LayoutUnit? size)
    {
        if (size is not { } value || value <= LayoutUnit.Zero)
        {
            return;
        }

        SpaceShortage = SpaceShortage is { } current
            ? LayoutUnit.Min(current, value)
            : value;
    }

    public void ClearShortage()
    {
        SpaceShortage = null;
    }

    public void ReportUnbreakableSize(LayoutUnit size)
    {
        UnbreakableSize = LayoutUnit.Max(UnbreakableSize, size);
    }

    // Ends the layout before an element with "column-span: all". The path is null if content before
    // it has to continue first.
    public void SetSpanner(SpannerPath? path)
    {
        SpannerPath = path;
        HasSpanner = true;
        HasInflowBreakInside = true;
    }

    // Only the values of the first child count.
    public void SetInitialBreakBefore(CssValueKeyword value)
    {
        InitialBreakBefore ??= value;
    }

    // The cells of a row are beside each other, so the values of all of them count.
    public void ReplaceBreakValues(CssValueKeyword before, CssValueKeyword after)
    {
        InitialBreakBefore = before;
        PreviousBreakAfter = after;
    }

    public void SetPageName(string? name)
    {
        PageName ??= name;
    }
}
