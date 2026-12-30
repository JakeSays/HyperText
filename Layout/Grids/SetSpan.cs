using System;

namespace HyperText.Layout.Grids;

// The sets of tracks that an item covers. The end does not belong to them.
internal readonly struct SetSpan : IEquatable<SetSpan>
{
    public int Start { get; }

    public int End { get; }

    public int Last => End - 1;

    public SetSpan(int start, int end)
    {
        Start = start;
        End = end;
    }

    public bool Equals(SetSpan other)
    {
        return Start == other.Start && End == other.End;
    }

    public override bool Equals(object? obj)
    {
        return obj is SetSpan other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Start, End);
    }

    public override string ToString()
    {
        return $"{Start} to {End}";
    }

    public static bool operator ==(SetSpan left, SetSpan right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(SetSpan left, SetSpan right)
    {
        return !left.Equals(right);
    }
}
