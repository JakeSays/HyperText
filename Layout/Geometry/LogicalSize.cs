using System;

namespace HyperText.Layout.Geometry;

// A size along the lines ("inline") and across them ("block"). For horizontal text, these are the
// width and the height.
internal struct LogicalSize : IEquatable<LogicalSize>
{
    public static readonly LogicalSize Indefinite = new(LayoutUnit.Indefinite, LayoutUnit.Indefinite);

    public LayoutUnit Inline { get; set; }

    public LayoutUnit Block { get; set; }

    public readonly bool IsEmpty => Inline.IsZero || Block.IsZero;

    public LogicalSize(LayoutUnit inline, LayoutUnit block)
    {
        Inline = inline;
        Block = block;
    }

    // Makes room for borders and similar sides. A size that is not known stays so.
    public readonly LogicalSize Shrink(BoxStrut insets)
    {
        return new LogicalSize(Shrink(Inline, insets.InlineSum), Shrink(Block, insets.BlockSum));
    }

    public readonly LogicalSize ClampIndefiniteToZero()
    {
        return new LogicalSize(Inline.ClampIndefiniteToZero(), Block.ClampIndefiniteToZero());
    }

    public readonly LogicalSize Swap()
    {
        return new LogicalSize(Block, Inline);
    }

    public readonly bool Equals(LogicalSize other)
    {
        return Inline == other.Inline && Block == other.Block;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is LogicalSize other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Inline, Block);
    }

    public override readonly string ToString()
    {
        return $"{Inline}x{Block}";
    }

    public static bool operator ==(LogicalSize left, LogicalSize right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(LogicalSize left, LogicalSize right)
    {
        return !left.Equals(right);
    }

    private static LayoutUnit Shrink(LayoutUnit size, LayoutUnit inset)
    {
        return size.IsIndefinite
            ? size
            : (size - inset).ClampNegativeToZero();
    }
}
