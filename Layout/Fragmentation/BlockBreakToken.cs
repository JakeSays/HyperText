// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Fragmentation;

// Where a box continues on the next page, or that it only starts there
internal sealed class BlockBreakToken : BreakToken
{
    public LayoutBox Box { get; }

    // The number of the fragment before the break. The first one has the number 0.
    public int SequenceNumber { get; }

    // The height of all fragments so far
    public LayoutUnit ConsumedBlockSize { get; }

    // How far content that cannot break hangs into the next page. The content there starts below
    // it.
    public LayoutUnit MonolithicOverflow { get; }

    // The children that continue. All of those before them are finished.
    public ImmutableArray<BreakToken> ChildTokens { get; } = [];

    // Whether the box does not have a fragment yet.
    public bool IsBreakBefore { get; }

    public bool IsForced { get; }

    // Whether the next page shows the same fragment again, such as the header of a table.
    public bool IsRepeated { get; }

    // Whether every remaining child has a token.
    public bool HasSeenAllChildren { get; }

    // Whether the box itself is finished, and only its content hangs over the end.
    public bool IsAtBlockEnd { get; }

    // Whether an element with "column-span: all" caused the break.
    public bool IsCausedBySpanner { get; }

    // Whether the marker of the list item still needs a line beside it.
    public bool HasListMarker { get; }

    // What only the layout of a certain kind of box needs, for example the rows of a table
    public object? Data { get; }

    public override bool IsInParallelFlow => IsAtBlockEnd;

    // Whether the box started on an earlier page and continues now.
    public bool IsBreakInside => !IsBreakBefore && !IsRepeated;

    // The number of the fragment after the break
    public int NextFragmentIndex => IsBreakBefore
        ? 0
        : SequenceNumber + 1;

    public BlockBreakToken(LayoutBox box, BreakBuilder builder, ImmutableArray<BreakToken> childTokens, bool hasListMarker)
    {
        Box = box;
        ChildTokens = childTokens;
        SequenceNumber = builder.SequenceNumber;
        ConsumedBlockSize = builder.ConsumedBlockSize;
        MonolithicOverflow = builder.MonolithicOverflow;
        HasSeenAllChildren = builder.HasSeenAllChildren;
        IsAtBlockEnd = builder.IsAtBlockEnd;
        IsCausedBySpanner = builder.HasSpanner;
        HasListMarker = hasListMarker;
        Data = builder.Data;
    }

    // A box that starts after the break
    private BlockBreakToken(LayoutBox box, bool isForced)
    {
        Box = box;
        HasListMarker = box is LayoutBlock { IsListItem: true };
        IsBreakBefore = true;
        IsForced = isForced;
    }

    // A box that appears again after the break
    private BlockBreakToken(LayoutBox box, int sequenceNumber)
    {
        Box = box;
        SequenceNumber = sequenceNumber;
        IsRepeated = true;
    }

    // The same place after another empty column
    private BlockBreakToken(BlockBreakToken other, LayoutUnit columnSize)
    {
        Box = other.Box;
        ChildTokens = other.ChildTokens;
        SequenceNumber = other.SequenceNumber + 1;
        ConsumedBlockSize = other.ConsumedBlockSize + columnSize;
        HasSeenAllChildren = other.HasSeenAllChildren;
        IsAtBlockEnd = other.IsAtBlockEnd;
        IsCausedBySpanner = other.IsCausedBySpanner;
        HasListMarker = other.HasListMarker;
        Data = other.Data;
    }

    // The end of the document or of another box, for an empty part after it
    private BlockBreakToken(LayoutBox box, LayoutUnit consumedBlockSize, bool isAtBlockEnd)
    {
        Box = box;
        ConsumedBlockSize = consumedBlockSize;
        HasSeenAllChildren = true;
        IsAtBlockEnd = isAtBlockEnd;
    }

    public static BlockBreakToken CreateEnd(LayoutBox box, LayoutUnit consumedBlockSize, bool isAtBlockEnd = false)
    {
        return new BlockBreakToken(box, consumedBlockSize, isAtBlockEnd);
    }

    public static BlockBreakToken CreateBreakBefore(LayoutBox box, bool isForced)
    {
        return new BlockBreakToken(box, isForced);
    }

    public static BlockBreakToken CreateRepeated(LayoutBox box, int sequenceNumber)
    {
        return new BlockBreakToken(box, sequenceNumber);
    }

    // An empty column is before the place where the box continues. Its height is the argument.
    public BlockBreakToken MoveBehind(LayoutUnit columnSize)
    {
        return new BlockBreakToken(this, columnSize);
    }

    public override string ToString()
    {
        return IsBreakBefore
            ? $"before {Box}"
            : $"{Box} {SequenceNumber} {ConsumedBlockSize}";
    }
}
