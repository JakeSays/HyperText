using System;

namespace HyperText.Layout.Geometry;

// Two limits for a size. For the content of a box, these are the width of the longest word and the
// width of the longest line.
internal struct MinMaxSizes : IEquatable<MinMaxSizes>
{
    public LayoutUnit Minimum { get; set; }

    public LayoutUnit Maximum { get; set; }

    public MinMaxSizes(LayoutUnit minimum, LayoutUnit maximum)
    {
        Minimum = minimum;
        Maximum = maximum;
    }

    public MinMaxSizes(LayoutUnit size)
        : this(size, size)
    {
    }

    // The width of a box that uses the available space only if its content needs it.
    public readonly LayoutUnit ShrinkToFit(LayoutUnit availableSize)
    {
        return LayoutUnit.Min(Maximum, LayoutUnit.Max(Minimum, availableSize));
    }

    // The smaller limit wins if the two contradict each other.
    public readonly LayoutUnit Clamp(LayoutUnit size)
    {
        return LayoutUnit.Max(Minimum, LayoutUnit.Min(size, Maximum));
    }

    // Lowers both limits to a size.
    public void Constrain(LayoutUnit maximum)
    {
        Minimum = LayoutUnit.Min(Minimum, maximum);
        Maximum = LayoutUnit.Min(Maximum, maximum);
    }

    // Raises both limits to a size.
    public void Encompass(LayoutUnit minimum)
    {
        Minimum = LayoutUnit.Max(Minimum, minimum);
        Maximum = LayoutUnit.Max(Maximum, minimum);
    }

    public void Encompass(MinMaxSizes other)
    {
        Minimum = LayoutUnit.Max(Minimum, other.Minimum);
        Maximum = LayoutUnit.Max(Maximum, other.Maximum);
    }

    public void Add(LayoutUnit size)
    {
        Minimum += size;
        Maximum += size;
    }

    public readonly bool Equals(MinMaxSizes other)
    {
        return Minimum == other.Minimum && Maximum == other.Maximum;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is MinMaxSizes other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Minimum, Maximum);
    }

    public override readonly string ToString()
    {
        return $"{Minimum} to {Maximum}";
    }

    public static bool operator ==(MinMaxSizes left, MinMaxSizes right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(MinMaxSizes left, MinMaxSizes right)
    {
        return !left.Equals(right);
    }
}
