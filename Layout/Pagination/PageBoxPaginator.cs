// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Layout.Absolute;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Pagination;

// Lays out the absolute boxes on paper. A box can relate to the paper itself, and then all pages
// show it if its position is fixed.
internal sealed class PageBoxPaginator : AbsoluteBoxPaginator
{
    // Creates another page at the end. The result is null if this would be too many pages.
    private readonly Func<BoxFragment?> _createPage;
    private readonly List<RepeatedBox> _repeatedBoxes = [];

    protected override FragmentainerKind Kind => FragmentainerKind.Page;

    public PageBoxPaginator(LayoutTree tree, ImmutableArray<PageFragment> pages, Func<BoxFragment?> createPage)
        : base(tree, tree.Root.Style.Direction)
    {
        _createPage = createPage;
        foreach (var page in pages)
        {
            AddPage(page.Content);
        }
    }

    // These boxes do not need more pages, but they are also on those that the other boxes need.
    public void AddRepeatedBoxes()
    {
        foreach (var box in _repeatedBoxes)
        {
            for (var i = box.FirstPage; i < PageCount; i++)
            {
                var offset = ToPhysical(box.Offset, box.Fragment, i);
                GetPageContent(i).AddPostponedBox(new FragmentLink(box.Fragment, offset));
            }
        }
    }

    protected override bool CreatePage()
    {
        if (_createPage() is not { } content)
        {
            return false;
        }

        AddPage(content);
        return true;
    }

    protected override void AddRemainingBox(OutOfFlowBox box, BoxPlace place)
    {
        throw new InvalidOperationException("Every box relates to an element or to the paper.");
    }

    protected override void LayoutBoxOfDocument(OutOfFlowBox box, int page, LayoutUnit? clipOffset)
    {
        var candidate = box.Move(new LogicalOffset(LayoutUnit.Zero, GetPageStart(page)));
        var layout = AnchoredLayout.Create(new AbsoluteContainer(Tree, FindAnchors), candidate, true);
        var offset = layout.Offset;
        if (!FindPage(ref offset, layout.Size.Block, clipOffset, out var firstPage))
        {
            return;
        }

        if (box.Box.Style.IsFixed)
        {
            _repeatedBoxes.Add(new RepeatedBox(box.Box.Layout(layout.CreateSpace()).Box, firstPage, offset));
        }
        else
        {
            LayoutParts(Tree.Root, box.Box, layout, firstPage, offset, clipOffset);
        }
    }

    // Finds the anchors of all pages, as if the pages were below each other.
    private ImmutableArray<AnchorPlace> FindAnchors(AnchorCollector collector)
    {
        for (var i = 0; i < PageCount; i++)
        {
            var content = GetPageContent(i);
            var rect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, GetPageStart(i)), content.GetSize(Direction));
            collector.AddAll(content, Direction.ToPhysical(rect, Tree.WindowSize).Offset);
        }

        foreach (var box in _repeatedBoxes)
        {
            var offset = box.Offset + new LogicalOffset(LayoutUnit.Zero, GetPageStart(box.FirstPage));
            var rect = new LogicalRect(offset, box.Fragment.GetSize(Direction));
            collector.Add(box.Fragment, Direction.ToPhysical(rect, Tree.WindowSize).Offset);
        }

        return collector.Finish();
    }

    // A box with "position: fixed", which is at the same place on every page
    private readonly struct RepeatedBox
    {
        public BoxFragment Fragment { get; }

        public int FirstPage { get; }

        public LogicalOffset Offset { get; }

        public RepeatedBox(BoxFragment fragment, int firstPage, LogicalOffset offset)
        {
            Fragment = fragment;
            FirstPage = firstPage;
            Offset = offset;
        }
    }
}
