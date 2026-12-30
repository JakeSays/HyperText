using System;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// The place of a cell in its table, after the table distributed its height.
internal readonly struct TableCellPlan : IEquatable<TableCellPlan>
{
    public BoxStrut Borders { get; }

    // The height of all rows that the cell spans
    public LayoutUnit SpanBlockSize { get; }

    public int StartColumn { get; }

    public bool IsInitialBlockSizeIndefinite { get; }

    public bool HasPercentageDescendant { get; }

    public TableCellPlan(
        BoxStrut borders,
        LayoutUnit spanBlockSize,
        int startColumn,
        bool isInitialBlockSizeIndefinite,
        bool hasPercentageDescendant)
    {
        Borders = borders;
        SpanBlockSize = spanBlockSize;
        StartColumn = startColumn;
        IsInitialBlockSizeIndefinite = isInitialBlockSizeIndefinite;
        HasPercentageDescendant = hasPercentageDescendant;
    }

    public bool Equals(TableCellPlan other)
    {
        return Borders == other.Borders
            && SpanBlockSize == other.SpanBlockSize
            && StartColumn == other.StartColumn
            && IsInitialBlockSizeIndefinite == other.IsInitialBlockSizeIndefinite
            && HasPercentageDescendant == other.HasPercentageDescendant;
    }

    public override bool Equals(object? obj)
    {
        return obj is TableCellPlan other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Borders, SpanBlockSize, StartColumn, IsInitialBlockSizeIndefinite, HasPercentageDescendant);
    }

    public static bool operator ==(TableCellPlan left, TableCellPlan right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(TableCellPlan left, TableCellPlan right)
    {
        return !left.Equals(right);
    }
}
