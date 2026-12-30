using System;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// Where a column of a table is, and how wide.
internal readonly struct TableColumnLocation : IEquatable<TableColumnLocation>
{
    public LayoutUnit Offset { get; }

    public LayoutUnit Size { get; }

    // Whether "visibility: collapse" hides the column.
    public bool IsCollapsed { get; }

    public TableColumnLocation(LayoutUnit offset, LayoutUnit size, bool isCollapsed)
    {
        Offset = offset;
        Size = size;
        IsCollapsed = isCollapsed;
    }

    public bool Equals(TableColumnLocation other)
    {
        return Offset == other.Offset && Size == other.Size && IsCollapsed == other.IsCollapsed;
    }

    public override bool Equals(object? obj)
    {
        return obj is TableColumnLocation other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Offset, Size, IsCollapsed);
    }

    public override string ToString()
    {
        return $"{Offset} {Size}";
    }

    public static bool operator ==(TableColumnLocation left, TableColumnLocation right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(TableColumnLocation left, TableColumnLocation right)
    {
        return !left.Equals(right);
    }
}
