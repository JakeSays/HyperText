// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Lists;
using HyperText.Style;

namespace HyperText.Layout.Pagination;

// The counters in the margins of pages, such as the number of the page. They start with those of
// the root element, because every page inherits from it. The other elements of the document do not
// have an effect.
internal sealed class PageCounters
{
    private const string PageName = "page";
    private const string PageCountName = "pages";

    private readonly int _pageCount;

    // The counters with the same name, from the outside to the inside. Null hides those before it.
    private readonly Dictionary<string, List<Counter?>> _counters = new(StringComparer.Ordinal);

    // The style is that of the root element, or null if the document does not have one.
    public PageCounters(ComputedStyle? root, int pageCount)
    {
        _pageCount = pageCount;
        if (root is null)
        {
            return;
        }

        foreach (var change in CounterChange.FindAll(root) ?? [])
        {
            Change(change, false);
        }

        if (CounterScopes.HasStyleContainment(root))
        {
            foreach (var counters in _counters.Values)
            {
                counters.Add(null);
            }
        }
    }

    // Every page calls this before its margins.
    public void EnterPage(ComputedStyle style)
    {
        var changes = CounterChange.FindAll(style);
        foreach (var change in changes ?? [])
        {
            // A new counter hides that of the document. A changed one stays the same counter, or
            // else it could not count the pages.
            if (change.Start is null || !Hide(change))
            {
                Change(change, true);
            }
        }

        if (CounterChange.Find(changes, PageName) is null)
        {
            Change(PageName, 1, false, true);
        }
    }

    // Every page calls this after its margins.
    public void LeavePage(ComputedStyle style)
    {
        foreach (var change in CounterChange.FindAll(style) ?? [])
        {
            if (change.Start is not null)
            {
                Restore(change.Name);
            }
        }
    }

    // Every box in a margin calls this before its content. Its counters never have an effect
    // outside.
    public void EnterMargin(ComputedStyle style)
    {
        foreach (var change in CounterChange.FindAll(style) ?? [])
        {
            if (!Hide(change))
            {
                Change(change, true);
            }
        }
    }

    // Every box in a margin calls this after its content.
    public void LeaveMargin(ComputedStyle style)
    {
        foreach (var change in CounterChange.FindAll(style) ?? [])
        {
            Restore(change.Name);
        }
    }

    // The numbers of all counters with the name, from the inside to the outside. There is always at
    // least one.
    public List<int> FindNumbers(string name)
    {
        if (name == PageCountName)
        {
            return [_pageCount];
        }

        var numbers = new List<int>();
        if (_counters.TryGetValue(name, out var counters))
        {
            var hasPageCounter = false;
            for (var i = counters.Count; i >= 1; i--)
            {
                if (counters[i - 1] is { } counter)
                {
                    numbers.Add(counter.Number);
                    hasPageCounter |= counter.IsPageCounter;
                }
                else if (hasPageCounter)
                {
                    break;
                }
            }
        }

        if (numbers.Count == 0)
        {
            numbers.Add(0);
        }

        return numbers;
    }

    private static int GetNumber(CounterChange change, int previousNumber)
    {
        return change.Start is not null || change.Number is not null
            ? change.CombinedNumber
            : CounterChange.Step(previousNumber, change.CombinedNumber);
    }

    private List<Counter?> GetCounters(string name)
    {
        if (!_counters.TryGetValue(name, out var counters))
        {
            counters = [];
            _counters.Add(name, counters);
        }

        return counters;
    }

    private void Change(CounterChange change, bool isPageCounter)
    {
        if (change.Start is not null)
        {
            GetCounters(change.Name).Add(new Counter(change.CombinedNumber, isPageCounter));
            return;
        }

        Change(change.Name, change.CombinedNumber, change.Number is not null, isPageCounter);
    }

    // Changes the innermost counter. If there is none, a new one begins here.
    private void Change(string name, int number, bool replaces, bool isPageCounter)
    {
        var counters = GetCounters(name);
        if (counters is [.., { } last])
        {
            last.Number = replaces
                ? number
                : CounterChange.Step(last.Number, number);
            return;
        }

        counters.Add(new Counter(number, isPageCounter));
    }

    // Starts a counter with the current number and hides the outer ones. The result is false if
    // there is nothing to hide.
    private bool Hide(CounterChange change)
    {
        if (!_counters.TryGetValue(change.Name, out var counters) || counters is not [.., { } last])
        {
            return false;
        }

        counters.Add(null);
        counters.Add(new Counter(GetNumber(change, last.Number), true));
        return true;
    }

    private void Restore(string name)
    {
        var counters = GetCounters(name);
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

    private sealed class Counter
    {
        public int Number { get; set; }

        // Whether the counter began on a page or in a margin, and not at the root element.
        public bool IsPageCounter { get; }

        public Counter(int number, bool isPageCounter)
        {
            Number = number;
            IsPageCounter = isPageCounter;
        }
    }
}
