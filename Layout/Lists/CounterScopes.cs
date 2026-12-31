// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Dom.Elements;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Lists;

// The numbers of all counters at the current place, while the tree builder goes through the
// document.
internal sealed class CounterScopes
{
    // The counters with the same name, from the outside to the inside. Null is the edge of an
    // element with "contain: style".
    private readonly Dictionary<string, List<ScopedCounter?>> _counters = new(StringComparer.Ordinal);

    // Every element with a box calls this before its content. The step is the difference between
    // items of the list, or null if the element does not have a marker.
    public void Enter(CounterOrigin origin, ComputedStyle style, int? itemStep = null)
    {
        var changes = CounterChange.FindAll(style);
        if (changes is not null)
        {
            foreach (var change in changes)
            {
                Apply(origin, change);
            }
        }

        // Lists have a counter even if the style sheets do not mention it.
        if (origin.Part is null && CounterChange.Find(changes, CounterChange.ListItemName) is null)
        {
            AddListCounter(origin, itemStep);
        }

        if (HasStyleContainment(style))
        {
            foreach (var counters in _counters.Values)
            {
                counters.Add(null);
            }
        }
    }

    // Every element with a box calls this after its content.
    public void Leave(CounterOrigin origin, ComputedStyle style)
    {
        if (HasStyleContainment(style))
        {
            foreach (var counters in _counters.Values)
            {
                LeaveContainment(counters);
            }
        }

        var changes = CounterChange.FindAll(style);
        if (changes is not null)
        {
            foreach (var change in changes)
            {
                if (change.Start is not null)
                {
                    RemoveIfHidden(origin, change.Name);
                }
            }
        }

        if (HasListCounter(origin) && CounterChange.Find(changes, CounterChange.ListItemName) is null)
        {
            RemoveIfHidden(origin, CounterChange.ListItemName);
        }
    }

    // The numbers of all counters with the name, from the inside to the outside. There is always at
    // least one.
    public List<int> FindNumbers(CounterOrigin origin, string name)
    {
        RemoveOld(origin, name);
        var numbers = new List<int>();
        if (_counters.TryGetValue(name, out var counters))
        {
            for (var i = counters.Count; i >= 1; i--)
            {
                if (counters[i - 1] is { } counter)
                {
                    numbers.Add(counter.Number);
                }
            }
        }

        if (numbers.Count == 0)
        {
            numbers.Add(0);
        }

        return numbers;
    }

    public static bool HasStyleContainment(ComputedStyle style)
    {
        return style.Containment.HasFlag(Containment.Style);
    }

    private static bool HasListCounter(CounterOrigin origin)
    {
        return origin.Part is null
            && origin.Element is OrderedListElement or UnorderedListElement or MenuElement or DirectoryElement or ListItemElement;
    }

    private static void LeaveContainment(List<ScopedCounter?> counters)
    {
        while (counters.Count > 0)
        {
            var isEdge = counters[^1] is null;
            counters.RemoveAt(counters.Count - 1);
            if (isEdge)
            {
                return;
            }
        }
    }

    private void Apply(CounterOrigin origin, CounterChange change)
    {
        RemoveOld(origin, change.Name);
        if (change.Start is not null)
        {
            Add(origin, change.Name, change.CombinedNumber);
            return;
        }

        Change(origin, change.Name, change.CombinedNumber, change.Number is not null);
    }

    private void AddListCounter(CounterOrigin origin, int? itemStep)
    {
        if (!HasListCounter(origin))
        {
            return;
        }

        RemoveOld(origin, CounterChange.ListItemName);
        if (itemStep is { } step)
        {
            // Unlike the marker, the counter does not follow the attribute "value". Chrome has the
            // same difference.
            Change(origin, CounterChange.ListItemName, step, false);
            return;
        }

        if (origin.Element is ListItemElement)
        {
            return;
        }

        var start = origin.Element is OrderedListElement list
            ? ListNumbers.GetNumberBefore(list)
            : 0;
        Add(origin, CounterChange.ListItemName, start);
    }

    // A new counter replaces that of an earlier sibling.
    private void Add(CounterOrigin origin, string name, int number)
    {
        if (!_counters.TryGetValue(name, out var counters))
        {
            counters = [];
            _counters.Add(name, counters);
        }

        if (counters is [.., { } last] && last.Origin.LayoutParent == origin.LayoutParent)
        {
            counters.RemoveAt(counters.Count - 1);
        }

        counters.Add(new ScopedCounter(origin, number));
    }

    // Changes the innermost counter. If there is none, a new one begins here.
    private void Change(CounterOrigin origin, string name, int number, bool replaces)
    {
        if (!_counters.TryGetValue(name, out var counters) || counters is [] or [.., null])
        {
            Add(origin, name, number);
            return;
        }

        var last = counters[^1]!;
        last.Number = replaces
            ? number
            : CounterChange.Step(last.Number, number);
    }

    // Removes the counters whose elements are not around the current one, and not before it either.
    private void RemoveOld(CounterOrigin origin, string name)
    {
        if (!_counters.TryGetValue(name, out var counters))
        {
            return;
        }

        while (counters is [.., { } last])
        {
            if (last.Origin.LayoutParent is not { } parent || origin.IsInside(parent))
            {
                return;
            }

            counters.RemoveAt(counters.Count - 1);
        }
    }

    // At the end of an element, removes its counter if the following elements use the one of an
    // element further outside.
    private void RemoveIfHidden(CounterOrigin origin, string name)
    {
        if (!_counters.TryGetValue(name, out var counters) || counters is not [.., { } previous, { } last] || last.Origin != origin)
        {
            return;
        }

        var isAncestor = previous.Origin.Part is null && origin.IsInside(previous.Origin.Element);
        var parent = previous.Origin.LayoutParent;
        if (isAncestor || (parent is not null && parent != origin.LayoutParent && origin.IsInside(parent)))
        {
            counters.RemoveAt(counters.Count - 1);
        }
    }

    // A counter with the element that created it.
    private sealed class ScopedCounter
    {
        public CounterOrigin Origin { get; }

        public int Number { get; set; }

        public ScopedCounter(CounterOrigin origin, int number)
        {
            Origin = origin;
            Number = number;
        }
    }
}
