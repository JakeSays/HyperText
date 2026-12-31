// Copyright 2013 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Layout.Grids;

// Creates a list of tracks from the value of a property.
internal sealed class TrackListBuilder
{
    private readonly ImmutableArray<CssValue> _values;
    private readonly bool _isSubgrid;
    private readonly ImmutableArray<TrackRepeater>.Builder _repeaters = ImmutableArray.CreateBuilder<TrackRepeater>();
    private readonly NamedLines _names = new();
    private readonly NamedLines _repeatedNames = new();
    private int _trackCount;
    private int _lineCount;

    // The number of the next line. The list of a subgrid only consists of lines, so each group in
    // brackets is a line of its own there.
    private int _line;
    private int _automaticStart;

    public TrackListBuilder(CssListValue value)
    {
        _values = value.Values;
        _isSubgrid = _values is [CssKeywordValue { Keyword: CssValueKeyword.Subgrid }, ..];
    }

    public TrackList Build()
    {
        var firstValue = _isSubgrid
            ? 1
            : 0;
        for (var i = firstValue; i < _values.Length; i++)
        {
            switch (_values[i])
            {
                case CssFunctionValue { Name: CssValueKeyword.Repeat, Arguments: [CssKeywordValue kind, CssListValue content] }:
                    AddAutomatic(kind.Keyword, content.Values);
                    break;
                case CssFunctionValue { Name: CssValueKeyword.Repeat, Arguments: [var count, CssListValue content] }:
                    Add(content.Values, int.Max(GridNumbers.Create(count), 0));
                    break;
                default:
                    Add([_values[i]], 1);
                    break;
            }
        }

        return new TrackList(_repeaters.DrainToImmutable(), _isSubgrid, _trackCount, _lineCount, _names, _repeatedNames, _automaticStart);
    }

    private void AddAutomatic(CssValueKeyword kind, ImmutableArray<CssValue> content)
    {
        var sizes = ReadContent(content, _repeatedNames, 0, 1, out var lineCount);
        var repeatKind = kind is CssValueKeyword.AutoFit
            ? TrackRepeatKind.AutoFit
            : TrackRepeatKind.AutoFill;
        _repeaters.Add(new TrackRepeater(sizes, lineCount, repeatKind));
        _automaticStart = _line;
        _line++;
    }

    private void Add(ImmutableArray<CssValue> content, int count)
    {
        // More tracks than possible do not have any effect.
        var size = CountLines(content);
        var usedCount = size == 0
            ? int.Min(count, 1)
            : int.Min(count, GridSpan.MaximumTrackCount / size);
        if (usedCount == 0 || _line + ((long)size * usedCount) > GridSpan.MaximumTrackCount)
        {
            return;
        }

        var sizes = ReadContent(content, _names, _line, usedCount, out _);
        var lineCount = size * usedCount;
        _line += lineCount;
        if (_isSubgrid)
        {
            _lineCount += lineCount;
        }
        else
        {
            _trackCount += lineCount;
        }

        if (size > 0)
        {
            _repeaters.Add(new TrackRepeater(sizes, size, TrackRepeatKind.Fixed, usedCount));
        }
    }

    // How many numbers of lines one repetition uses
    private int CountLines(ImmutableArray<CssValue> content)
    {
        var count = 0;
        foreach (var value in content)
        {
            if (value is CssLineNamesValue == _isSubgrid)
            {
                count++;
            }
        }

        return count;
    }

    private ImmutableArray<TrackSize> ReadContent(
        ImmutableArray<CssValue> content,
        NamedLines names,
        int firstLine,
        int count,
        out int lineCount)
    {
        lineCount = CountLines(content);
        var sizes = ImmutableArray.CreateBuilder<TrackSize>();
        var line = firstLine;
        foreach (var value in content)
        {
            if (value is CssLineNamesValue lineNames)
            {
                foreach (var name in lineNames.Names)
                {
                    names.Add(name, new LineSeries(line, int.Max(lineCount, 1), count));
                }

                if (_isSubgrid)
                {
                    line++;
                }
            }
            else
            {
                sizes.Add(TrackSize.Create(value));
                line++;
            }
        }

        return sizes.DrainToImmutable();
    }
}
