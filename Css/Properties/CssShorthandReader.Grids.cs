// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Grids, and the lines between columns and rows.
internal sealed partial class CssShorthandReader
{
    private bool ReadGrid()
    {
        var start = _stream.Position;
        if (ReadGridTemplate(out var rows, out var columns, out var areas) && _values.IsAtValueEnd())
        {
            Add(CssPropertyId.GridTemplateRows, rows);
            Add(CssPropertyId.GridTemplateColumns, columns);
            Add(CssPropertyId.GridTemplateAreas, areas);
            AddInitial(CssPropertyId.GridAutoFlow);
            AddInitial(CssPropertyId.GridAutoColumns);
            AddInitial(CssPropertyId.GridAutoRows);
            return true;
        }

        _stream.Restore(start);
        return _values.PeekKeyword() is CssValueKeyword.Dense or CssValueKeyword.AutoFlow
            ? ReadAutomaticRows()
            : ReadAutomaticColumns();
    }

    // Reads "auto-flow 100px / 1fr 2fr".
    private bool ReadAutomaticRows()
    {
        if (ReadAutomaticFlow(CssValueKeyword.Row) is not { } flow)
        {
            return false;
        }

        var rows = CssInitialValues.GetValue(CssPropertyId.GridAutoRows);
        if (!_values.SkipSlash())
        {
            if (_values.ReadGridAutomaticTracks() is not { } sizes || !_values.SkipSlash())
            {
                return false;
            }

            rows = sizes;
        }

        if (_values.ReadGridTracks() is not { } columns)
        {
            return false;
        }

        Add(CssPropertyId.GridTemplateColumns, columns);
        Add(CssPropertyId.GridTemplateRows, None);
        Add(CssPropertyId.GridTemplateAreas, None);
        Add(CssPropertyId.GridAutoFlow, flow, true);
        AddInitial(CssPropertyId.GridAutoColumns);
        Add(CssPropertyId.GridAutoRows, rows, true);
        return true;
    }

    // Reads "1fr 2fr / auto-flow 100px".
    private bool ReadAutomaticColumns()
    {
        if (_values.ReadGridTracks() is not { } rows || !_values.SkipSlash() || ReadAutomaticFlow(CssValueKeyword.Column) is not { } flow)
        {
            return false;
        }

        var columns = _values.ReadGridAutomaticTracks() ?? CssInitialValues.GetValue(CssPropertyId.GridAutoColumns);
        Add(CssPropertyId.GridTemplateColumns, None);
        Add(CssPropertyId.GridTemplateRows, rows);
        Add(CssPropertyId.GridTemplateAreas, None);
        Add(CssPropertyId.GridAutoFlow, flow, true);
        Add(CssPropertyId.GridAutoColumns, columns, true);
        AddInitial(CssPropertyId.GridAutoRows);
        return true;
    }

    // The word "dense" can be on both sides of "auto-flow".
    private CssValue? ReadAutomaticFlow(CssValueKeyword direction)
    {
        var dense = _values.ReadKeyword(CssValueKeyword.Dense);
        if (!_values.SkipKeyword(CssValueKeyword.AutoFlow))
        {
            return null;
        }

        dense ??= _values.ReadKeyword(CssValueKeyword.Dense);
        if (dense is null)
        {
            return CssKeywordValue.Create(direction);
        }

        return direction is CssValueKeyword.Column
            ? new CssListValue(CssListSeparator.Space, [CssKeywordValue.Create(direction), dense])
            : dense;
    }

    private void AddInitial(CssPropertyId property)
    {
        Add(property, CssInitialValues.GetValue(property), true);
    }

    private bool ReadGridTemplate()
    {
        if (!ReadGridTemplate(out var rows, out var columns, out var areas))
        {
            return false;
        }

        Add(CssPropertyId.GridTemplateRows, rows);
        Add(CssPropertyId.GridTemplateColumns, columns);
        Add(CssPropertyId.GridTemplateAreas, areas);
        return true;
    }

    // Reads "rows / columns", rows with the names of their areas, or the word "none".
    private bool ReadGridTemplate(out CssValue rows, out CssValue columns, out CssValue areas)
    {
        rows = None;
        columns = None;
        areas = None;
        var start = _stream.Position;
        if (_values.ReadGridTracks() is { } simpleRows && _values.SkipSlash() && _values.ReadGridTracks() is { } simpleColumns)
        {
            rows = simpleRows;
            columns = simpleColumns;
            return true;
        }

        _stream.Restore(start);
        if (_values.ReadGridRowsWithAreas(out var namedRows, out var namedColumns, out var foundAreas)
            && namedRows is not null
            && namedColumns is not null
            && foundAreas is not null)
        {
            rows = namedRows;
            columns = namedColumns;
            areas = foundAreas;
            return true;
        }

        _stream.Restore(start);
        return _values.SkipKeyword(CssValueKeyword.None);
    }

    // Reads up to four lines with "/" between them. A name for the start also applies to the end.
    private bool ReadGridArea()
    {
        var properties = CssProperties.GetLonghands(_shorthand);
        var lines = new CssValue[properties.Length];
        var count = 0;
        do
        {
            if (count == lines.Length || _values.ReadGridLine() is not { } line)
            {
                return false;
            }

            lines[count] = line;
            count++;
        }
        while (_values.SkipSlash());

        for (var i = 0; i < lines.Length; i++)
        {
            if (i >= count)
            {
                // The first half of the properties is for the start in both directions, and the
                // second half for the end.
                var opposite = lines[int.Max(i - (lines.Length / 2), 0)];
                lines[i] = opposite is CssIdentifierValue
                    ? opposite
                    : Automatic;
            }

            Add(properties[i], lines[i]);
        }

        return true;
    }

    // Reads the lines of one gap after the other: "2px solid red, repeat(auto, 1px dotted)".
    private bool ReadGapRules()
    {
        var widths = ImmutableArray.CreateBuilder<CssValue>();
        var styles = ImmutableArray.CreateBuilder<CssValue>();
        var colors = ImmutableArray.CreateBuilder<CssValue>();
        var hasAutomaticRepeat = false;
        while (!_stream.IsAtEnd)
        {
            var isRepeat = _values.PeekFunction() is CssValueKeyword.Repeat;
            var isValid = isRepeat
                ? ReadGapRepeat(ref hasAutomaticRepeat, widths, styles, colors)
                : ReadSingleGapRule(widths, styles, colors);
            if (!isValid)
            {
                return false;
            }

            if (!_values.SkipComma())
            {
                break;
            }
        }

        if (widths.Count == 0)
        {
            return false;
        }

        var width = new CssListValue(CssListSeparator.Comma, widths.DrainToImmutable());
        var style = new CssListValue(CssListSeparator.Comma, styles.DrainToImmutable());
        var color = new CssListValue(CssListSeparator.Comma, colors.DrainToImmutable());
        foreach (var property in CssProperties.GetLonghands(_shorthand))
        {
            var value = property switch
            {
                CssPropertyId.ColumnRuleWidth or CssPropertyId.RowRuleWidth => width,
                CssPropertyId.ColumnRuleStyle or CssPropertyId.RowRuleStyle => style,
                CssPropertyId.ColumnRuleColor or CssPropertyId.RowRuleColor => color,
                _ => throw new InvalidOperationException("The property does not belong to a line between columns."),
            };
            Add(property, value);
        }

        return true;
    }

    private bool ReadSingleGapRule(
        ImmutableArray<CssValue>.Builder widths,
        ImmutableArray<CssValue>.Builder styles,
        ImmutableArray<CssValue>.Builder colors)
    {
        if (!_values.ReadGapRule(out var width, out var style, out var color))
        {
            return false;
        }

        widths.Add(width);
        styles.Add(style);
        colors.Add(color);
        return true;
    }

    private bool ReadGapRepeat(
        ref bool hasAutomaticRepeat,
        ImmutableArray<CssValue>.Builder widths,
        ImmutableArray<CssValue>.Builder styles,
        ImmutableArray<CssValue>.Builder colors)
    {
        var repeatedWidths = ImmutableArray.CreateBuilder<CssValue>();
        var repeatedStyles = ImmutableArray.CreateBuilder<CssValue>();
        var repeatedColors = ImmutableArray.CreateBuilder<CssValue>();
        CssValue? count;
        using (var block = _stream.EnterTentativeBlock())
        {
            _stream.SkipWhiteSpace();
            count = _values.ReadGapRepetition();
            var isAutomatic = count is CssKeywordValue;
            if (count is null || (isAutomatic && hasAutomaticRepeat) || !_values.SkipComma())
            {
                return false;
            }

            hasAutomaticRepeat |= isAutomatic;
            while (!_stream.IsAtEnd)
            {
                if (!ReadSingleGapRule(repeatedWidths, repeatedStyles, repeatedColors))
                {
                    return false;
                }

                if (!_values.SkipComma())
                {
                    break;
                }
            }

            if (repeatedWidths.Count == 0 || !block.Complete())
            {
                return false;
            }
        }

        _stream.SkipWhiteSpace();
        widths.Add(CreateRepeat(repeatedWidths));
        styles.Add(CreateRepeat(repeatedStyles));
        colors.Add(CreateRepeat(repeatedColors));
        return true;

        CssFunctionValue CreateRepeat(ImmutableArray<CssValue>.Builder values)
        {
            return new CssFunctionValue(CssValueKeyword.Repeat, [count, new CssListValue(CssListSeparator.Comma, values.DrainToImmutable())]);
        }
    }

    // The distances of the lines from the edges, and after "/" from the lines that cross them.
    private bool ReadGapRuleInset()
    {
        const int DistanceCount = 4;
        var properties = CssProperties.GetLonghands(_shorthand);
        if (_values.ReadLonghand(properties[0]) is not { } edgeStart)
        {
            return false;
        }

        var edgeEnd = _values.ReadLonghand(properties[1]) ?? edgeStart;
        var crossingStart = edgeStart;
        var crossingEnd = edgeEnd;
        if (_values.SkipSlash())
        {
            if (_values.ReadLonghand(properties[2]) is not { } start)
            {
                return false;
            }

            crossingStart = start;
            crossingEnd = _values.ReadLonghand(properties[2]) ?? start;
        }

        CssValue[] distances = [edgeStart, edgeEnd, crossingStart, crossingEnd];
        for (var i = 0; i < properties.Length; i++)
        {
            Add(properties[i], distances[i % DistanceCount]);
        }

        return true;
    }
}
