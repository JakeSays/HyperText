// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;

namespace HyperText.Layout.Columns;

// The way from the content of the columns to an element with "column-span: all", one box after the
// other. The first layout of the columns finds it. The next ones have to know which boxes contain
// the element, because nothing after it can be beside it.
internal sealed class SpannerPath
{
    public LayoutBox Box { get; }

    // The next box, or null if this is the element itself
    public SpannerPath? Child { get; }

    // The element at the end of the path
    public LayoutBox Spanner => Child?.Spanner ?? Box;

    public SpannerPath(LayoutBox box, SpannerPath? child = null)
    {
        Box = box;
        Child = child;
    }

    // The rest of the path, or null if the element is not in this child
    public SpannerPath? FindInside(LayoutBox child)
    {
        return Child is not null && Child.Box == child
            ? Child
            : null;
    }
}
