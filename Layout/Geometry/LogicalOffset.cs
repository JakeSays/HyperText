using System;

namespace HyperText.Layout.Geometry;

// A position from the start of the lines and from the start of the block.
internal struct LogicalOffset : IEquatable<LogicalOffset>
{
    public LayoutUnit Inline { get; set; }

    public LayoutUnit Block { get; set; }

    public LogicalOffset(LayoutUnit inline, LayoutUnit block)
    {
        Inline = inline;
        Block = block;
    }

    public readonly bool Equals(LogicalOffset other)
    {
        return Inline == other.Inline && Block == other.Block;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is LogicalOffset other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Inline, Block);
    }

    public override readonly string ToString()
    {
        return $"{Inline},{Block}";
    }

    public static LogicalOffset operator +(LogicalOffset left, LogicalOffset right)
    {
        return new LogicalOffset(left.Inline + right.Inline, left.Block + right.Block);
    }

    public static LogicalOffset operator -(LogicalOffset left, LogicalOffset right)
    {
        return new LogicalOffset(left.Inline - right.Inline, left.Block - right.Block);
    }

    public static bool operator ==(LogicalOffset left, LogicalOffset right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(LogicalOffset left, LogicalOffset right)
    {
        return !left.Equals(right);
    }
}
