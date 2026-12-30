// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Columns;

// The content of balanced columns, divided at the breaks that the style demands. The other breaks go to where the content is highest, which
// results in a first guess for the height of the columns.
internal sealed class ContentRuns
{
    // The highest columns come first.
    private readonly PriorityQueue<ContentRun, int> _runs = new();

    public LayoutUnit LargestContentSize { get; private set; }

    public LayoutUnit LargestColumnSize => _runs.Peek().ColumnSize;

    public void Add(LayoutUnit contentSize)
    {
        Enqueue(new ContentRun(contentSize, 1));
        LargestContentSize = LayoutUnit.Max(LargestContentSize, contentSize);
    }

    public void DistributeBreaks(int columnCount)
    {
        for (var i = _runs.Count; i < columnCount && LargestColumnSize > LayoutUnit.Zero.AddPart(); i++)
        {
            var run = _runs.Dequeue();
            Enqueue(new ContentRun(run.ContentSize, run.ColumnCount + 1));
        }
    }

    private void Enqueue(ContentRun run)
    {
        _runs.Enqueue(run, -run.ColumnSize.RawValue);
    }

    private readonly struct ContentRun
    {
        public LayoutUnit ContentSize { get; }

        public int ColumnCount { get; }

        // The smallest height with which the content fits into its columns
        public LayoutUnit ColumnSize => LayoutUnit.Ceiling(ContentSize.ToSingle() / ColumnCount);

        public ContentRun(LayoutUnit contentSize, int columnCount)
        {
            ContentSize = contentSize;
            ColumnCount = columnCount;
        }
    }
}
