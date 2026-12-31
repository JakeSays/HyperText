// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Floats;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Ruby;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

// The part of an item that belongs to one line.
internal sealed class LinePart
{
    public InlineItem Item { get; }

    // The characters in the text of the whole block
    public int Start { get; }

    public int End { get; set; }

    public int Length => End - Start;

    // The width on the line with everything beside it, such as margins.
    public LayoutUnit InlineSize { get; set; }

    // The glyphs. They are missing for a text that is too long, as long as the place for the break
    // is not known.
    public ShapedText? Shape { get; set; }

    public Hyphen? Hyphen { get; set; }

    // Whether the line displays the hyphen.
    public bool IsHyphenated { get; set; }

    public BoxStrut Margins { get; set; }

    public BoxStrut Borders { get; set; }

    public BoxStrut Padding { get; set; }

    // The layout of a box that is a part of the line
    public LayoutResult? Result { get; set; }

    public PlacedFloat? Float { get; set; }

    // The floating boxes before this one. The line needs them if it turns out that the box belongs
    // to the next line.
    public ExclusionSpace? ExclusionSpaceBeforeFloat { get; set; }

    // Whether a floating box up to here has to wait until the line is complete, because it is too
    // wide.
    public bool HasWaitingFloats { get; set; }

    // The distance to the content before, which results from "text-align: justify".
    public LayoutUnit SpacingBefore { get; set; }

    // The base text and the annotation if the part stands for a whole ruby column, or null
    public RubyColumn? RubyColumn { get; set; }

    // How far the annotation of the ruby column can hang over the text after it
    public LayoutUnit PendingEndOverhang { get; set; }

    public bool CanBreakAfter { get; set; }

    public bool CanBreakInside { get; set; }

    // Whether the line can end between any two letters if another way does not exist.
    public bool BreaksAnywhere { get; }

    // Whether something visible is in the line up to here.
    public bool CreatesLine { get; set; }

    // Whether the part consists of spaces that hang over the end of the line.
    public bool HasOnlyHangingSpaces { get; set; }

    // Whether the part consists of spaces that have the direction of the line instead of that of
    // the text.
    public bool HasOnlyDirectionlessSpaces { get; set; }

    public InlinePosition StartPosition => new(Item.Index, Start);

    public InlinePosition EndPosition => new(Item.Index, End);

    public LinePart(InlineItem item, int start, int end, bool breaksAnywhere, bool createsLine, bool hasWaitingFloats)
    {
        Item = item;
        Start = start;
        End = end;
        BreaksAnywhere = breaksAnywhere;
        CreatesLine = createsLine;
        HasWaitingFloats = hasWaitingFloats;
    }

    public LinePart Clone()
    {
        return (LinePart)MemberwiseClone();
    }

    public override string ToString()
    {
        return $"{Item.Kind} {Start}-{End} {InlineSize}";
    }
}
