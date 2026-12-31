// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Grids and the lines between their cells
internal sealed partial class CssShorthandBuilder
{
    // The shorthand contains either the template, or the size of the automatic rows or columns
    // together with the other half of the template. Chrome returns all parts with slashes between
    // them instead, which is not valid CSS.
    private CssValue? BuildGrid()
    {
        var flow = Read(CssPropertyId.GridAutoFlow);
        var rows = Read(CssPropertyId.GridTemplateRows);
        var columns = Read(CssPropertyId.GridTemplateColumns);
        var areas = Read(CssPropertyId.GridTemplateAreas);
        var automaticRows = Read(CssPropertyId.GridAutoRows);
        var automaticColumns = Read(CssPropertyId.GridAutoColumns);
        var hasUsualRows = IsUsualTrack(automaticRows);
        var hasUsualColumns = IsUsualTrack(automaticColumns);
        if (hasUsualRows && hasUsualColumns && IsKeyword(flow, CssValueKeyword.Row))
        {
            return BuildGridTemplate([rows, columns, areas]);
        }

        if (!IsKeyword(areas, CssValueKeyword.None))
        {
            return null;
        }

        if (ContainsKeyword(flow, CssValueKeyword.Column))
        {
            return hasUsualRows && IsKeyword(columns, CssValueKeyword.None)
                ? JoinWithSlashes([rows, BuildFlow(automaticColumns, hasUsualColumns)])
                : null;
        }

        return hasUsualColumns && IsKeyword(rows, CssValueKeyword.None)
            ? JoinWithSlashes([BuildFlow(automaticRows, hasUsualRows), columns])
            : null;

        CssListValue BuildFlow(CssValue tracks, bool isUsual)
        {
            var values = ImmutableArray.CreateBuilder<CssValue>();
            values.Add(CssKeywordValue.Create(CssValueKeyword.AutoFlow));
            if (ContainsKeyword(flow, CssValueKeyword.Dense))
            {
                values.Add(CssKeywordValue.Create(CssValueKeyword.Dense));
            }

            if (!isUsual)
            {
                values.Add(tracks);
            }

            return JoinWithSpaces(values.DrainToImmutable());
        }
    }

    // The parts are the rows, the columns and the areas.
    private static CssValue? BuildGridTemplate(ImmutableArray<CssValue> parts)
    {
        const int AreasIndex = 2;
        var rows = parts[0];
        var columns = parts[1];
        if (parts[AreasIndex] is not CssGridAreasValue areas)
        {
            return IsKeyword(rows, CssValueKeyword.None) && IsKeyword(columns, CssValueKeyword.None)
                ? rows
                : JoinWithSlashes([rows, columns]);
        }

        if (!IsExplicitTrackList(rows) || BuildNamedRows(((CssListValue)rows).Values, areas) is not { } namedRows)
        {
            return null;
        }

        if (IsKeyword(columns, CssValueKeyword.None))
        {
            return namedRows;
        }

        return IsExplicitTrackList(columns)
            ? JoinWithSlashes([namedRows, columns])
            : null;
    }

    // Puts the names of the areas before the size of their row. The result is null if the numbers
    // of rows differ.
    private static CssListValue? BuildNamedRows(ImmutableArray<CssValue> tracks, CssGridAreasValue areas)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        var row = 0;
        foreach (var track in tracks)
        {
            if (track is CssLineNamesValue)
            {
                values.Add(track);
                continue;
            }

            if (row == areas.RowCount)
            {
                return null;
            }

            values.Add(new CssStringValue(areas.GetRowText(row)));
            row++;
            if (!IsKeyword(track, CssValueKeyword.Auto))
            {
                values.Add(track);
            }
        }

        return row == areas.RowCount
            ? JoinWithSpaces(values.DrainToImmutable())
            : null;
    }

    // Beside areas, a list of tracks can contain neither repetitions nor "subgrid".
    private static bool IsExplicitTrackList(CssValue value)
    {
        if (value is not CssListValue list)
        {
            return false;
        }

        foreach (var track in list.Values)
        {
            if (track is CssFunctionValue { Name: CssValueKeyword.Repeat } || IsKeyword(track, CssValueKeyword.Subgrid))
            {
                return false;
            }
        }

        return true;
    }

    // The parts are the start of the row, the start of the column, the end of the row, and the end
    // of the column.
    private static CssValue BuildGridArea(ImmutableArray<CssValue> parts)
    {
        const int RowEndIndex = 2;
        const int ColumnEndIndex = 3;
        var count = 1;
        if (IsNecessaryLine(parts[1], parts[ColumnEndIndex]))
        {
            count = parts.Length;
        }
        else if (IsNecessaryLine(parts[0], parts[RowEndIndex]))
        {
            count = ColumnEndIndex;
        }
        else if (IsNecessaryLine(parts[0], parts[1]))
        {
            count = RowEndIndex;
        }

        return JoinWithSlashes(parts[..count]);
    }

    private static CssValue BuildGridLines(ImmutableArray<CssValue> parts)
    {
        return IsNecessaryLine(parts[0], parts[1])
            ? JoinWithSlashes(parts)
            : parts[0];
    }

    // If a line is missing in the shorthand, it has the same name as the other one. If that one has
    // a number instead of a name, the missing line is "auto".
    private static bool IsNecessaryLine(CssValue start, CssValue line)
    {
        return start is CssIdentifierValue
            ? !CssValue.AreEqual(start, line)
            : !IsKeyword(line, CssValueKeyword.Auto);
    }

    private static bool IsUsualTrack(CssValue value)
    {
        return value is CssListValue { Values: [CssKeywordValue { Keyword: CssValueKeyword.Auto }] } || IsKeyword(value, CssValueKeyword.Auto);
    }

    private static bool ContainsKeyword(CssValue value, CssValueKeyword keyword)
    {
        if (value is not CssListValue list)
        {
            return IsKeyword(value, keyword);
        }

        foreach (var item in list.Values)
        {
            if (IsKeyword(item, keyword))
            {
                return true;
            }
        }

        return false;
    }
}
