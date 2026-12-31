// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Ruby;

// A piece of base text together with its annotation, as a part of a line. Both of them are lines of
// their own, and the wider one decides about the width. See
// https://drafts.csswg.org/css-ruby/#ruby-layout.
internal sealed class RubyColumn
{
    public LineInfo BaseLine { get; }

    public LineInfo Annotation { get; }

    // Whether the annotation is below the base text.
    public bool IsBelow { get; }

    // The number of the start tag of the annotation. This item can be in an earlier line.
    public int AnnotationStartItem { get; }

    // Where the column continues from the line before, or null if it starts here
    public RubyContinuation? Start { get; }

    // Where the column continues on the next line, or null if it ends here
    public RubyContinuation? End { get; set; }

    // The space after the last character of the base text, which results from "text-align: justify"
    public LayoutUnit LastCharacterSpacing { get; set; }

    // How far the annotation already hangs over the spaces after the column
    public LayoutUnit EndOverhang { get; set; }

    public LayoutUnit Width => LayoutUnit.Max(BaseLine.Width, Annotation.Width);

    public RubyColumn(LineInfo baseLine, LineInfo annotation, bool isBelow, int annotationStartItem, RubyContinuation? start)
    {
        AnnotationStartItem = annotationStartItem;
        BaseLine = baseLine;
        Annotation = annotation;
        IsBelow = isBelow;
        Start = start;
    }
}
