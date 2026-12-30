// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Scrolling;

namespace HyperText.Painting.ScrollMarks;

// Finds the mark in a group for the content that the user currently sees.
internal sealed class ScrollMarkSelector
{
    private readonly LayoutTree _tree;
    private readonly BoxFragment _page;
    private readonly PageScrollers _scrollers;
    private readonly ScrollMarkStore _store;

    public ScrollMarkSelector(LayoutTree tree, BoxFragment page, PageScrollers scrollers, ScrollMarkStore store)
    {
        _tree = tree;
        _page = page;
        _scrollers = scrollers;
        _store = store;
    }

    // Starts with the closest box around all destinations. If the visible part of its content is another box that scrolls, the search continues in that one.
    public ScrollMark? Choose(List<ScrollMark> marks)
    {
        if (marks.Count == 0)
        {
            return null;
        }

        var candidates = CreateCandidates(marks);
        var scroller = FindCommonScroller(marks);
        while (candidates.TryGetValue(scroller, out var innerCandidates) && ChooseIn(scroller, innerCandidates) is { } candidate)
        {
            if (candidate.Mark is { } mark)
            {
                return mark;
            }

            scroller = (LayoutBox)candidate.Node!;
        }

        return null;
    }

    // The destinations and the boxes with destinations, for each box that scrolls to them
    private Dictionary<LayoutBox, List<ScrollMarkCandidate>> CreateCandidates(List<ScrollMark> marks)
    {
        var result = new Dictionary<LayoutBox, List<ScrollMarkCandidate>>();
        var scrollers = new Dictionary<LayoutBox, ScrollMarkCandidate>();
        foreach (var mark in marks)
        {
            Add(mark.Scroller, new ScrollMarkCandidate(mark));
            if (mark.Scroller == _tree.Root)
            {
                continue;
            }

            // As in Chrome, a box is in the list once for each of its marks.
            if (!scrollers.TryGetValue(mark.Scroller, out var candidate))
            {
                candidate = new ScrollMarkCandidate(mark.Scroller);
                scrollers.Add(mark.Scroller, candidate);
            }

            Add(ScrollMark.FindScroller(mark.Scroller.Parent, _tree), candidate);
        }

        return result;

        void Add(LayoutBox scroller, ScrollMarkCandidate candidate)
        {
            if (!result.TryGetValue(scroller, out var list))
            {
                list = [];
                result.Add(scroller, list);
            }

            list.Add(candidate);
        }
    }

    private LayoutBox FindCommonScroller(List<ScrollMark> marks)
    {
        LayoutNode common = marks[0].Scroller;
        foreach (var mark in marks)
        {
            while (!mark.Scroller.IsInside(common) && common.Parent is { } parent)
            {
                common = parent;
            }
        }

        return ScrollMark.FindScroller(common, _tree);
    }

    // The direction of the blocks is more important. If this is not enough, the other one decides, and finally the last candidate wins.
    private ScrollMarkCandidate? ChooseIn(LayoutBox scroller, List<ScrollMarkCandidate> candidates)
    {
        ScrollState? state;
        BoxFragment fragment;
        PhysicalOffset offset;
        PhysicalOffset corner;
        if (scroller == _tree.Root)
        {
            // The content of the window keeps its place on the page, and the window moves.
            state = WindowScrolling.CreateState(_tree);
            fragment = _page;
            offset = default;
            corner = state?.Position ?? default;
        }
        else if (_scrollers.Find(new ScrollTarget(scroller)) is { } container)
        {
            state = container.State;
            fragment = container.Fragment;
            offset = container.Offset;
            corner = offset;
        }
        else
        {
            return null;
        }

        if (state is null)
        {
            return null;
        }

        var nodes = new HashSet<LayoutNode>();
        foreach (var candidate in candidates)
        {
            if (candidate.Node is { } node)
            {
                nodes.Add(node);
            }
        }

        var areas = new ContentAreaFinder(fragment, offset, nodes);
        nodes.RemoveWhere(areas.Contains);
        if (nodes.Count > 0)
        {
            areas.AddMissing(new ContentAreaFinder(_page, default, nodes, true));
        }

        var position = _store.FindDestination(scroller) ?? state.Position;
        var isSecondaryHorizontal = scroller.Style.Direction.IsHorizontal;
        var selection = new ScrollMarkChooser(state, corner, position, areas, !isSecondaryHorizontal).Choose(candidates);
        if (selection is [var single])
        {
            return single;
        }

        var secondaryCandidates = selection.Count == 0
            ? candidates
            : selection;
        selection = new ScrollMarkChooser(state, corner, position, areas, isSecondaryHorizontal).Choose(secondaryCandidates);
        return selection.Count == 0
            ? null
            : selection[^1];
    }
}
