using System;
using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Layout.Grids;

// The property "grid-template-areas". Each area also defines the lines around it, for example
// "menu-start" and "menu-end".
internal sealed class GridTemplateAreas
{
    public const string StartSuffix = "-start";
    public const string EndSuffix = "-end";

    private NamedLines? _columnLines;
    private NamedLines? _rowLines;

    public ImmutableDictionary<string, GridArea> Areas { get; }

    public int ColumnCount { get; }

    public int RowCount { get; }

    public GridTemplateAreas(ImmutableDictionary<string, GridArea> areas, int columnCount, int rowCount)
    {
        Areas = areas;
        ColumnCount = columnCount;
        RowCount = rowCount;
    }

    // The result is null for the word "none".
    public static GridTemplateAreas? Create(CssValue value)
    {
        if (value is not CssGridAreasValue template)
        {
            return null;
        }

        var areas = ImmutableDictionary.CreateBuilder<string, GridArea>(StringComparer.Ordinal);
        foreach (var area in template.Areas)
        {
            areas[area.Name] = new GridArea(
                GridSpan.CreateFinal(area.ColumnStart, area.ColumnEnd),
                GridSpan.CreateFinal(area.RowStart, area.RowEnd));
        }

        return new GridTemplateAreas(areas.ToImmutable(), template.ColumnCount, template.RowCount);
    }

    public int GetTrackCount(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? ColumnCount
            : RowCount;
    }

    public NamedLines GetLines(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _columnLines ??= CreateLines(axis)
            : _rowLines ??= CreateLines(axis);
    }

    private NamedLines CreateLines(GridAxis axis)
    {
        var lines = new NamedLines();
        foreach (var (name, area) in Areas)
        {
            var span = area.GetSpan(axis);
            lines.Add(name + StartSuffix, new LineSeries(span.Start));
            lines.Add(name + EndSuffix, new LineSeries(span.End));
        }

        return lines;
    }
}
