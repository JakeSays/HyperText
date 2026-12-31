using System;

namespace HyperText.Layout.Grids;

// A place during the search for a free cell. The major line is that of a row, unless the grid fills
// its columns first.
internal readonly struct GridPosition : IComparable<GridPosition>
{
    public int MajorLine { get; }

    public int MinorLine { get; }

    public GridPosition(int majorLine, int minorLine)
    {
        MajorLine = majorLine;
        MinorLine = minorLine;
    }

    public int CompareTo(GridPosition other)
    {
        return MajorLine == other.MajorLine
            ? MinorLine.CompareTo(other.MinorLine)
            : MajorLine.CompareTo(other.MajorLine);
    }

    public override string ToString()
    {
        return $"{MajorLine}, {MinorLine}";
    }

    public static bool operator <(GridPosition left, GridPosition right)
    {
        return left.CompareTo(right) < 0;
    }

    public static bool operator >(GridPosition left, GridPosition right)
    {
        return left.CompareTo(right) > 0;
    }

    public static bool operator <=(GridPosition left, GridPosition right)
    {
        return left.CompareTo(right) <= 0;
    }

    public static bool operator >=(GridPosition left, GridPosition right)
    {
        return left.CompareTo(right) >= 0;
    }
}
