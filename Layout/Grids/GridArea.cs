using System;

namespace HyperText.Layout.Grids;

// A rectangle in a grid.
internal readonly struct GridArea : IEquatable<GridArea>
{
    public static readonly GridArea Automatic = new(GridSpan.SingleAutomatic, GridSpan.SingleAutomatic);

    public GridSpan Columns { get; }

    public GridSpan Rows { get; }

    public GridArea(GridSpan columns, GridSpan rows)
    {
        Columns = columns;
        Rows = rows;
    }

    public GridSpan GetSpan(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? Columns
            : Rows;
    }

    public GridArea ReplaceSpan(GridAxis axis, GridSpan span)
    {
        return axis is GridAxis.Columns
            ? new GridArea(span, Rows)
            : new GridArea(Columns, span);
    }

    // Exchanges rows and columns.
    public GridArea Transpose()
    {
        return new GridArea(Rows, Columns);
    }

    public bool Equals(GridArea other)
    {
        return Columns == other.Columns && Rows == other.Rows;
    }

    public override bool Equals(object? obj)
    {
        return obj is GridArea other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Columns, Rows);
    }

    public override string ToString()
    {
        return $"columns {Columns}, rows {Rows}";
    }

    public static bool operator ==(GridArea left, GridArea right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(GridArea left, GridArea right)
    {
        return !left.Equals(right);
    }
}
