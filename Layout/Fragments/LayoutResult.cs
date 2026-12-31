// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Fragments;

// The fragment of a box or line, and what its container needs to know to continue after it.
internal sealed class LayoutResult
{
    private readonly Fragment? _fragment;

    public LayoutStatus Status { get; }

    // The space that led to this result
    public ConstraintSpace Space { get; }

    // The number of the layout of the page that created this result
    public int LayoutNumber { get; }

    // How often the tree had put absolute boxes into finished columns before this result. The boxes
    // change the fragments, so an earlier result must not be used again.
    public int ColumnNumber { get; }

    public Fragment Fragment => _fragment!;

    public BoxFragment Box => (BoxFragment)_fragment!;

    // The position in the formatting context. The second part is null if the box is empty, so that
    // the margins before and after it touch each other.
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

    // Whether another height of the box can change its content, although nothing there has a height
    // in percent.
    public bool HasStretchedDescendant { get; }

    // Whether the height was not known during the layout of the content.
    public bool IsInitialBlockSizeIndefinite { get; }

    // The space after a line that ends with "<br clear=...>"
    public LayoutUnit? ClearanceAfterLine { get; }

    // How much of the line does not count for the height of the block, because of the property
    // "text-box-trim". It is null for every line but the last one.
    public LayoutUnit? EndTrim { get; }

    // How far the annotations of a line hang over its end. The next line has to leave room for
    // them.
    public LayoutUnit AnnotationOverflow { get; }

    // The free space at the end of a line, or of the last line in a block, that the annotations of
    // the next line can use.
    public LayoutUnit AnnotationSpace { get; }

    // How far a line moved because of its annotations. The distance is negative if the line moved
    // up.
    public LayoutUnit AnnotationOffset { get; }

    // The number of columns of a table
    public int TableColumnCount { get; }

    // The number of lines after the box that are still within the limit of "-webkit-line-clamp"
    public int? RemainingLines { get; }

    // What the container needs to know about breaks in the box, or null if the box cannot break.
    public BreakResult? Breaks { get; }

    // The smallest height that was missing for a part of the content, or null if everything fits
    // into the column. This is also for lines, because floating boxes in them can break.
    public LayoutUnit? SpaceShortage { get; }

    // The height of the highest part of the content that must not break, but only in the first
    // layout of columns
    public LayoutUnit UnbreakableSize { get; }

    public LayoutResult(FragmentBuilder builder, LayoutStatus status, Fragment? fragment)
    {
        if (builder is BoxFragmentBuilder { Breaks: { } breaks })
        {
            if (builder.Node is LayoutBox box && box.Containment.HasFlag(Containment.Layout))
            {
                // Breaks before the first child and after the last one do not concern anything
                // outside.
                breaks.ReplaceBreakValues(CssValueKeyword.Auto, CssValueKeyword.Auto);
            }

            Breaks = new BreakResult(breaks, builder.Space.Fragmentainer is not null, fragment is BoxFragment { Part.Token: not null });
        }

        _fragment = fragment;
        Status = status;
        SpaceShortage = builder.SpaceShortage;
        UnbreakableSize = builder.UnbreakableSize;
        LayoutNumber = builder.Node.Tree.LayoutNumber;
        ColumnNumber = builder.Node.Tree.ColumnNumber;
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
        EndTrim = builder.EndTrim;
        AnnotationOverflow = builder.AnnotationOverflow;
        AnnotationSpace = builder.AnnotationSpace;
        AnnotationOffset = builder.AnnotationOffset;
        TableColumnCount = builder.TableColumnCount;
        RemainingLines = builder.RemainingLines;
    }

    // An earlier result for a box that moved as a whole.
    public LayoutResult(LayoutResult other, ConstraintSpace space, MarginStrut endMarginStrut, LayoutUnit? blockOffset, LayoutUnit distance)
    {
        _fragment = other._fragment;
        Status = other.Status;
        LayoutNumber = other.LayoutNumber;
        ColumnNumber = other.ColumnNumber;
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
        AnnotationSpace = other.AnnotationSpace;
        TableColumnCount = other.TableColumnCount;
        RemainingLines = other.RemainingLines;
        Breaks = other.Breaks;
        SpaceShortage = other.SpaceShortage;
        UnbreakableSize = other.UnbreakableSize;
    }

    // A line of text from an earlier attempt that is now at another place. Nothing but text is
    // around it.
    public LayoutResult(LineFragment line, ConstraintSpace space, LayoutUnit lineOffset, LayoutUnit blockOffset)
    {
        _fragment = line;
        Status = LayoutStatus.Success;
        LayoutNumber = line.Node.Tree.LayoutNumber;
        ColumnNumber = line.Node.Tree.ColumnNumber;
        Space = space;
        LineOffset = lineOffset;
        BlockOffset = blockOffset;
        LineBlockOffset = blockOffset;
        ExclusionSpace = space.ExclusionSpace;
    }

    // Where the box continues on the next page, or null if the box is complete or this is a line.
    public BlockBreakToken? FindBlockToken()
    {
        return (_fragment as BoxFragment)?.Part?.Token;
    }
}
