// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Absolute;

// Lays out the absolute boxes of a container, after the size of the container is known.
internal readonly struct OutOfFlowLayout
{
    private readonly BoxFragmentBuilder _builder;
    private readonly LayoutBox _container;

    // The absolute boxes that relate to an ancestor
    private readonly List<OutOfFlowBox> _remaining = [];

    private OutOfFlowLayout(BoxFragmentBuilder builder)
    {
        _builder = builder;
        _container = builder.Box!;
    }

    // Whether the position of an absolute box relates to this container, and not to an ancestor of
    // it.
    public static bool IsContainer(LayoutBox container, LayoutBox box)
    {
        var containsBox = box.Style.IsFixed
            ? container.ContainsFixedBoxes
            : container.ContainsAbsoluteBoxes;
        return containsBox || container == container.Tree.Root;
    }

    // Whether the position of at least some absolute boxes can relate to this container.
    public static bool CanBeContainer(LayoutBox container)
    {
        return container == container.Tree.Root || container.ContainsAbsoluteBoxes;
    }

    // Adds all absolute boxes that relate to the box of the builder. The others remain for its
    // ancestors.
    public static void Run(BoxFragmentBuilder builder)
    {
        if (!builder.HasOutOfFlowCandidates)
        {
            return;
        }

        var layout = new OutOfFlowLayout(builder);
        var isInvolved = builder.Breaks is { } breaks && BoxBreaks.IsInvolved(builder.Space, breaks.PreviousToken);
        if (isInvolved && builder.Space.Fragmentainer is not { HasKnownSize: false })
        {
            layout.Postpone();
        }
        else
        {
            layout.Run();
        }

        builder.OutOfFlowCandidates.AddRange(layout._remaining);
    }

    // Boxes that relate to the innermost inline elements are first, because they can be anchors for
    // the others. The rest has the order of the document.
    private static int Compare(OutOfFlowBox first, OutOfFlowBox second)
    {
        if (first.InlineContainer != second.InlineContainer)
        {
            var depths = (second.InlineContainer?.CountAncestors() ?? 0).CompareTo(first.InlineContainer?.CountAncestors() ?? 0);
            if (depths != 0)
            {
                return depths;
            }
        }

        if (first.Box == second.Box)
        {
            return 0;
        }

        return first.Box.IsBefore(second.Box)
            ? -1
            : 1;
    }

    // If the container can continue on the next page or in the next column, its size is only known
    // after the layout of all of them. The first layout of columns does not do this, because the
    // boxes also count for their height.
    private void Postpone()
    {
        foreach (var candidate in _builder.OutOfFlowCandidates)
        {
            if (IsContainer(candidate))
            {
                _builder.PostponedBoxes ??= [];
                _builder.PostponedBoxes.Add(candidate);
                _builder.HasPostponedBoxes = true;
            }
            else
            {
                _remaining.Add(candidate);
            }
        }

        _builder.OutOfFlowCandidates.Clear();
    }

    // A box can contain further absolute boxes that also relate to this container.
    private void Run()
    {
        while (_builder.OutOfFlowCandidates.Count > 0)
        {
            var candidates = _builder.OutOfFlowCandidates.ToArray();
            _builder.OutOfFlowCandidates.Clear();
            if (_container.Tree.HasAnchors)
            {
                Array.Sort(candidates, static (first, second) => Compare(first.FindContainer(), second.FindContainer()));
            }

            foreach (var candidate in candidates)
            {
                // If the box relates to an ancestor, it does not get its inline element here,
                // because the lines around this container still add the relative position of this
                // element.
                var box = candidate.FindContainer();
                if (IsContainer(box))
                {
                    _builder.HasPostponedBoxes |= _builder.Space.Fragmentainer is not null;
                    var layout = AnchoredLayout.Create(new AbsoluteContainer(_builder), box);
                    var result = layout.Layout(out var offset);
                    _builder.AddResult(result, offset);
                    Run();
                }
                else
                {
                    _remaining.Add(candidate);
                }
            }
        }
    }

    private bool IsContainer(OutOfFlowBox candidate)
    {
        return candidate.InlineContainer is { } inline
            ? inline.FindContainingBox() == _container
            : IsContainer(_container, candidate.Box);
    }
}
