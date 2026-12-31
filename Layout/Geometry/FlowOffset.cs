using System;

namespace HyperText.Layout.Geometry;

// A position in a formatting context, which is the area where floating boxes affect the lines
// around them. The position in the line starts at the left side of the lines, whatever the
// direction of the text.
internal struct FlowOffset : IEquatable<FlowOffset>
{
    public LayoutUnit Line { get; set; }

    public LayoutUnit Block { get; set; }

    public FlowOffset(LayoutUnit line, LayoutUnit block)
    {
        Line = line;
        Block = block;
    }

    // Moves the position down to the end of floating boxes.
    public readonly FlowOffset MoveBelow(LayoutUnit clearance)
    {
        return new FlowOffset(Line, LayoutUnit.Max(Block, clearance));
    }

    public readonly bool Equals(FlowOffset other)
    {
        return Line == other.Line && Block == other.Block;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is FlowOffset other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Line, Block);
    }

    public override readonly string ToString()
    {
        return $"{Line},{Block}";
    }

    public static bool operator ==(FlowOffset left, FlowOffset right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(FlowOffset left, FlowOffset right)
    {
        return !left.Equals(right);
    }
}
