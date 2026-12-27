// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Layout.Constraints;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Fragments;

// The fragment of a box or line, and what its container needs to know to continue after it.
internal sealed class LayoutResult
{
    private readonly Fragment? _fragment;

    public LayoutStatus Status { get; }

    // The space that led to this result
    public ConstraintSpace Space { get; }

    // The number of the layout of the page that created this result
    public int LayoutNumber { get; }

    public Fragment Fragment => _fragment!;

    public BoxFragment Box => (BoxFragment)_fragment!;

    // The position in the formatting context. The second part is null if the box is empty, so that the margins before and after
    // it touch each other.
    public LayoutUnit LineOffset { get; }

    public LayoutUnit? BlockOffset { get; }

    // The position of a line, which can be below that of its block because of floating boxes.
    public LayoutUnit? LineBlockOffset { get; }

    // The margins at the end that still can collapse with those of the next box
    public MarginStrut EndMarginStrut { get; }

    // The floating boxes before and inside of the box
    public ExclusionSpace ExclusionSpace { get; }

    public AdjoiningObjects AdjoiningObjects { get; }

    // The height of the content with borders and paddings, whatever the style says.
    public LayoutUnit IntrinsicBlockSize { get; }

    public bool IsSelfCollapsing { get; }

    // Whether the property "clear" moved the box down.
    public bool IsPushedByFloats { get; }

    // Whether the margins of the content collapse with those before the box.
    public bool HasModifiedMarginStrut { get; }

    public bool HasPercentageDescendant { get; }

    // Whether another height of the box can change its content, although nothing there has a height in percent.
    public bool HasStretchedDescendant { get; }

    // Whether the height was not known during the layout of the content.
    public bool IsInitialBlockSizeIndefinite { get; }

    // The space after a line that ends with "<br clear=...>"
    public LayoutUnit? ClearanceAfterLine { get; }

    // The number of columns of a table
    public int TableColumnCount { get; }

    public LayoutResult(FragmentBuilder builder, LayoutStatus status, Fragment? fragment)
    {
        _fragment = fragment;
        Status = status;
        LayoutNumber = builder.Node.Tree.LayoutNumber;
        Space = builder.Space;
        LineOffset = builder.LineOffset;
        BlockOffset = builder.BlockOffset;
        LineBlockOffset = builder.LineBlockOffset;
        EndMarginStrut = builder.EndMarginStrut;
        ExclusionSpace = builder.ExclusionSpace;
        AdjoiningObjects = builder.AdjoiningObjects;
        IntrinsicBlockSize = builder.IntrinsicBlockSize;
        IsSelfCollapsing = builder.IsSelfCollapsing;
        IsPushedByFloats = builder.IsPushedByFloats;
        HasModifiedMarginStrut = builder.HasModifiedMarginStrut;
        HasPercentageDescendant = builder.HasPercentageDescendant;
        HasStretchedDescendant = builder.HasStretchedDescendant;
        IsInitialBlockSizeIndefinite = builder.IsInitialBlockSizeIndefinite;
        ClearanceAfterLine = builder.ClearanceAfterLine;
        TableColumnCount = builder.TableColumnCount;
    }

    // An earlier result for a box that moved as a whole.
    public LayoutResult(LayoutResult other, ConstraintSpace space, MarginStrut endMarginStrut, LayoutUnit? blockOffset, LayoutUnit distance)
    {
        _fragment = other._fragment;
        Status = other.Status;
        LayoutNumber = other.LayoutNumber;
        Space = space;
        LineOffset = space.FlowOffset.Line;
        BlockOffset = blockOffset;
        EndMarginStrut = endMarginStrut;
        ExclusionSpace = ExclusionSpace.Merge(
            other.ExclusionSpace,
            other.Space.ExclusionSpace,
            space.ExclusionSpace,
            new FlowOffset(LineOffset - other.LineOffset, distance));
        AdjoiningObjects = other.AdjoiningObjects;
        IntrinsicBlockSize = other.IntrinsicBlockSize;
        IsSelfCollapsing = other.IsSelfCollapsing;
        IsPushedByFloats = other.IsPushedByFloats;
        HasModifiedMarginStrut = other.HasModifiedMarginStrut;
        HasPercentageDescendant = other.HasPercentageDescendant;
        HasStretchedDescendant = other.HasStretchedDescendant;
        IsInitialBlockSizeIndefinite = other.IsInitialBlockSizeIndefinite;
        TableColumnCount = other.TableColumnCount;
    }
}
