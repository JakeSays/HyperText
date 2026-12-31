// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Values;
using HyperText.Layout.Grids;

namespace HyperText.Layout.Gaps;

// Distributes the values of a property such as "column-rule-color" to the gaps. The list starts
// again after its end, except if it contains "repeat(auto, …)", which fills all gaps between the
// values before and after it.
internal sealed class GapValues
{
    private readonly List<ImmutableArray<CssValue>> _parts = [];

    // The number of gaps up to the end of each part
    private readonly List<long> _ends = [];
    private readonly ImmutableArray<CssValue> _automaticValues = [];

    // The gaps with the automatic values
    private readonly long _automaticStart;
    private readonly long _automaticCount;

    public GapValues(CssValue values, int gapCount)
    {
        if (values is not CssListValue list)
        {
            AddPart([values], 1);
            return;
        }

        foreach (var item in list.Values)
        {
            switch (item)
            {
                case CssFunctionValue { Arguments: [CssKeywordValue, CssListValue automatic] }:
                    _automaticStart = _ends.Count == 0
                        ? 0
                        : _ends[^1];
                    _automaticValues = automatic.Values;
                    break;
                case CssFunctionValue { Arguments: [var count, CssListValue repeated] }:
                    AddPart(repeated.Values, GridNumbers.Create(count));
                    break;
                default:
                    AddPart([item], 1);
                    break;
            }
        }

        if (!_automaticValues.IsEmpty)
        {
            var fixedCount = _ends.Count == 0
                ? 0
                : _ends[^1];
            _automaticCount = long.Max(0, gapCount - fixedCount);
        }
    }

    public CssValue GetValue(int gap)
    {
        long index = gap;
        if (_automaticValues.IsEmpty)
        {
            index %= _ends[^1];
        }
        else if (index >= _automaticStart + _automaticCount)
        {
            index -= _automaticCount;
        }
        else if (index >= _automaticStart)
        {
            return _automaticValues[(int)((index - _automaticStart) % _automaticValues.Length)];
        }

        // The first part whose end is behind the gap
        var found = _ends.BinarySearch(index);
        var part = found >= 0
            ? found + 1
            : ~found;
        var start = part == 0
            ? 0
            : _ends[part - 1];
        return _parts[part][(int)((index - start) % _parts[part].Length)];
    }

    // Each value of the list once, even if the style repeats it
    public List<CssValue> FindDistinctValues()
    {
        var values = new List<CssValue>(_automaticValues);
        foreach (var part in _parts)
        {
            values.AddRange(part);
        }

        return values;
    }

    private void AddPart(ImmutableArray<CssValue> values, int count)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "The number of repetitions is not positive.");
        }

        var start = _ends.Count == 0
            ? 0
            : _ends[^1];
        _parts.Add(values);
        _ends.Add(start + ((long)count * values.Length));
    }
}
