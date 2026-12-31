// Copyright 2021 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Layout.Gaps;

namespace HyperText.Layout.Grids;

// What a grid needs for its first page and to continue on the next one
internal sealed class GridContinuation
{
    private readonly GridPageState _state;

    public List<GridItem> Items { get; }

    public ImmutableArray<GridPartItem> Parts { get; }

    // The values of "break-before" and "break-after" between the rows, starting before the first
    // one
    public ImmutableArray<CssValueKeyword> BreakValues { get; }

    // The gaps as if pages did not exist, or null if they do not matter
    public GridGaps? Gaps { get; }

    public GridContinuation(
        List<GridItem> items,
        ImmutableArray<GridPartItem> parts,
        ImmutableArray<CssValueKeyword> breakValues,
        GridGaps? gaps,
        GridPageState state)
    {
        Items = items;
        Parts = parts;
        BreakValues = breakValues;
        Gaps = gaps;
        _state = state;
    }

    // The state after another page
    public GridContinuation Continue(GridPageState state)
    {
        return new GridContinuation(Items, Parts, BreakValues, Gaps, state);
    }

    public GridPageState CopyState()
    {
        return _state.Copy();
    }
}
