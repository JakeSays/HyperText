using System;
using System.Collections.Immutable;

namespace HyperText.Layout.Grids;

// The places of all items in a grid
internal sealed class GridPlacement : IEquatable<GridPlacement>
{
    public GridLineResolver Lines { get; }

    // The areas in the order of the items
    public ImmutableArray<GridArea> Areas { get; }

    // How many tracks are before the first one of the style
    public int ColumnOffset { get; }

    public int RowOffset { get; }

    public GridPlacement(GridLineResolver lines, ImmutableArray<GridArea> areas, int columnOffset, int rowOffset)
    {
        Lines = lines;
        Areas = areas;
        ColumnOffset = columnOffset;
        RowOffset = rowOffset;
    }

    public int GetOffset(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? ColumnOffset
            : RowOffset;
    }

    public bool Equals(GridPlacement? other)
    {
        return other is not null
            && ColumnOffset == other.ColumnOffset
            && RowOffset == other.RowOffset
            && Areas.AsSpan().SequenceEqual(other.Areas.AsSpan());
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as GridPlacement);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Areas.Length, ColumnOffset, RowOffset);
    }
}
