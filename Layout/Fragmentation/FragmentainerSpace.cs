// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Fragmentation;

// The page or column that a box is on, as far as the layout of the box depends on it. A box that
// cannot break does not have one.
internal sealed class FragmentainerSpace : IEquatable<FragmentainerSpace>
{
    // Everything that also counts for a box with a formatting context of its own
    private const FragmentainerTraits InheritedTraits = FragmentainerTraits.IsInsideBreakAvoid
        | FragmentainerTraits.IsBalanced
        | FragmentainerTraits.IgnoresForcedBreaks;

    public FragmentainerKind Kind { get; }

    // The height is indefinite in the first layout of columns, which only finds out how high the
    // content is.
    public LayoutUnit BlockSize { get; }

    // The distance of the box from the start of the page, or a negative number if the box starts on
    // an earlier one.
    public LayoutUnit Offset { get; }

    // The name of the page from the property "page" of the box or of its ancestors, or null
    public string? PageName { get; }

    public FragmentainerTraits Traits { get; }

    // Breaks that are worse than this are not allowed as long as the content can move to the next
    // page.
    public BreakAppeal MinimumAppeal { get; }

    public bool HasKnownSize => !BlockSize.IsIndefinite;

    // Whether nothing on the page is before the box.
    public bool IsAtStart => Offset <= LayoutUnit.Zero || Traits.HasFlag(FragmentainerTraits.IsAfterMargin);

    public bool RequiresContentBeforeBreaking => Traits.HasFlag(FragmentainerTraits.RequiresContentBeforeBreaking);

    public bool IsInsideBreakAvoid => Traits.HasFlag(FragmentainerTraits.IsInsideBreakAvoid);

    public bool IsBalanced => Traits.HasFlag(FragmentainerTraits.IsBalanced);

    public bool AllowsSpanners => Traits.HasFlag(FragmentainerTraits.AllowsSpanners);

    public FragmentainerSpace(
        FragmentainerKind kind,
        LayoutUnit blockSize,
        LayoutUnit offset = default,
        string? pageName = null,
        FragmentainerTraits traits = FragmentainerTraits.None,
        BreakAppeal minimumAppeal = BreakAppeal.LastResort)
    {
        Kind = kind;
        BlockSize = blockSize;
        Offset = offset;
        PageName = pageName;
        Traits = traits;
        MinimumAppeal = minimumAppeal;
    }

    // The same page for something at a distance from the box
    public FragmentainerSpace Move(LayoutUnit distance)
    {
        return new FragmentainerSpace(Kind, BlockSize, Offset + distance, PageName, Traits, MinimumAppeal);
    }

    // The same page for a box at a distance that does not have to stay together with its container.
    // The last argument is the part of the distance that is the margin of a floating box.
    public FragmentainerSpace MoveTo(LayoutBox box, LayoutUnit distance, LayoutUnit margin = default)
    {
        var offset = Offset + distance;
        var traits = Traits & InheritedTraits;
        if (offset > LayoutUnit.Zero && offset - margin <= LayoutUnit.Zero)
        {
            traits |= FragmentainerTraits.IsAfterMargin;
        }

        return new FragmentainerSpace(Kind, BlockSize, offset, FindPageName(box), traits, MinimumAppeal);
    }

    // The same page, but something else needs a part of it.
    public FragmentainerSpace Reserve(LayoutUnit size)
    {
        var blockSize = HasKnownSize
            ? (BlockSize - size).ClampNegativeToZero()
            : BlockSize;
        return new FragmentainerSpace(Kind, blockSize, Offset, PageName, Traits, MinimumAppeal);
    }

    // The same page for a child of the box. The offset is relative to the page, and only the traits
    // are those of the child.
    public FragmentainerSpace CreateForChild(LayoutBox? child, LayoutUnit blockSize, LayoutUnit offset, FragmentainerTraits traits)
    {
        return new FragmentainerSpace(Kind, blockSize, offset, FindPageName(child), (Traits & InheritedTraits) | traits, MinimumAppeal);
    }

    // Whether only the place and the height of the page can differ.
    public bool HasSameContext(FragmentainerSpace other)
    {
        return Kind == other.Kind
            && PageName == other.PageName
            && Traits == other.Traits
            && MinimumAppeal == other.MinimumAppeal;
    }

    public bool HasSamePlace(FragmentainerSpace other)
    {
        return BlockSize == other.BlockSize && Offset == other.Offset;
    }

    public bool Equals(FragmentainerSpace? other)
    {
        return other is not null && HasSameContext(other) && HasSamePlace(other);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as FragmentainerSpace);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Kind, BlockSize, Offset, PageName, Traits, MinimumAppeal);
    }

    // Only pages have a name.
    private string? FindPageName(LayoutBox? box)
    {
        return Kind is FragmentainerKind.Page && box is not null
            ? BreakValues.FindPageName(box.Style) ?? PageName
            : PageName;
    }
}
