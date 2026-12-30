using System;

namespace HyperText.Layout.Geometry;

// An area in a formatting context. An end at the maximum means that the area does not end.
internal struct FlowRect : IEquatable<FlowRect>
{
    public FlowOffset Start { get; set; }

    public FlowOffset End { get; set; }

    public readonly LayoutUnit LineStart => Start.Line;

    public readonly LayoutUnit LineEnd => End.Line;

    public readonly LayoutUnit BlockStart => Start.Block;

    public readonly LayoutUnit BlockEnd => End.Block;

    public readonly LayoutUnit BlockSize => End.Block == LayoutUnit.Maximum
        ? LayoutUnit.Maximum
        : End.Block - Start.Block;

    public readonly LayoutUnit InlineSize
    {
        get
        {
            if (End.Line != LayoutUnit.Maximum)
            {
                return End.Line - Start.Line;
            }

            return Start.Line == LayoutUnit.Maximum
                ? LayoutUnit.Zero
                : LayoutUnit.Maximum;
        }
    }

    public FlowRect(FlowOffset start, FlowOffset end)
    {
        Start = start;
        End = end;
    }

    public readonly bool Equals(FlowRect other)
    {
        return Start == other.Start && End == other.End;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is FlowRect other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Start, End);
    }

    public override readonly string ToString()
    {
        return $"{Start} - {End}";
    }

    public static bool operator ==(FlowRect left, FlowRect right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(FlowRect left, FlowRect right)
    {
        return !left.Equals(right);
    }
}
