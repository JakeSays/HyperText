// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// Collects the areas of a grid row by row. Each area has to be a complete rectangle.
internal sealed class CssGridAreaBuilder
{
    private readonly Dictionary<string, CssGridArea> _areas = new(StringComparer.Ordinal);

    private int _rowCount;
    private int _columnCount;

    // Adds a row such as "head head ." with one name for each column. The result is false if the
    // row does not fit the others.
    public bool AddRow(ReadOnlySpan<char> text)
    {
        var names = ReadNames(text);
        if (names.Count == 0 || (_rowCount > 0 && names.Count != _columnCount))
        {
            return false;
        }

        _columnCount = names.Count;
        for (var start = 0; start < names.Count;)
        {
            var end = start + 1;
            while (end < names.Count && names[end] == names[start] && names[start] != CssGridAreasValue.EmptyCell)
            {
                end++;
            }

            if (names[start] != CssGridAreasValue.EmptyCell && !AddCells(names[start], start, end))
            {
                return false;
            }

            start = end;
        }

        _rowCount++;
        return true;
    }

    // The result is null if the grid is empty.
    public CssGridAreasValue? Create()
    {
        return _rowCount == 0
            ? null
            : new CssGridAreasValue([.. _areas.Values], _rowCount, _columnCount);
    }

    private bool AddCells(string name, int start, int end)
    {
        var rowStart = _rowCount;
        if (_areas.TryGetValue(name, out var area))
        {
            if (area.RowEnd != _rowCount || area.ColumnStart != start || area.ColumnEnd != end)
            {
                return false;
            }

            rowStart = area.RowStart;
        }

        _areas[name] = new CssGridArea(name, rowStart, _rowCount + 1, start, end);
        return true;
    }

    // Several points in a row are a single empty cell. The result is empty if a character is not
    // possible in a name.
    private static List<string> ReadNames(ReadOnlySpan<char> text)
    {
        var names = new List<string>();
        var position = 0;
        while (position < text.Length)
        {
            var start = position;
            if (CssCharacters.IsWhiteSpace(text[position]))
            {
                position++;
            }
            else if (text[position] is '.')
            {
                position += CountPoints(text[position..]);
                names.Add(CssGridAreasValue.EmptyCell);
            }
            else
            {
                while (position < text.Length && CssCharacters.IsName(text[position]))
                {
                    position++;
                }

                if (position == start)
                {
                    return [];
                }

                names.Add(text[start..position].ToString());
            }
        }

        return names;
    }

    private static int CountPoints(ReadOnlySpan<char> text)
    {
        var end = text.IndexOfAnyExcept('.');
        return end < 0
            ? text.Length
            : end;
    }
}
