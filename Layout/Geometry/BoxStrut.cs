using System;

namespace HyperText.Layout.Geometry;

// The width of something on the four sides of a box, such as its margins, borders or paddings,
// relative to the direction of the text.
internal struct BoxStrut : IEquatable<BoxStrut>
{
    public LayoutUnit InlineStart { get; set; }

    public LayoutUnit InlineEnd { get; set; }

    public LayoutUnit BlockStart { get; set; }

    public LayoutUnit BlockEnd { get; set; }

    public readonly LayoutUnit InlineSum => InlineStart + InlineEnd;

    public readonly LayoutUnit BlockSum => BlockStart + BlockEnd;

    public readonly LogicalOffset StartOffset => new(InlineStart, BlockStart);

    public readonly bool IsZero => InlineStart.IsZero && InlineEnd.IsZero && BlockStart.IsZero && BlockEnd.IsZero;

    public BoxStrut(LayoutUnit inlineStart, LayoutUnit inlineEnd, LayoutUnit blockStart, LayoutUnit blockEnd)
    {
        InlineStart = inlineStart;
        InlineEnd = inlineEnd;
        BlockStart = blockStart;
        BlockEnd = blockEnd;
    }

    // The side where the coordinates of a line start: the left one in horizontal text, whatever its
    // direction.
    public readonly LayoutUnit GetLineLeft(bool isRightToLeft)
    {
        return isRightToLeft
            ? InlineEnd
            : InlineStart;
    }

    public readonly LayoutUnit GetLineRight(bool isRightToLeft)
    {
        return isRightToLeft
            ? InlineStart
            : InlineEnd;
    }

    // Exchanges the start and the end of the block, for lines whose top is at the end of the block.
    public readonly BoxStrut FlipBlock(bool isFlipped)
    {
        return isFlipped
            ? new BoxStrut(InlineStart, InlineEnd, BlockEnd, BlockStart)
            : this;
    }

    public readonly bool Equals(BoxStrut other)
    {
        return InlineStart == other.InlineStart
            && InlineEnd == other.InlineEnd
            && BlockStart == other.BlockStart
            && BlockEnd == other.BlockEnd;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is BoxStrut other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(InlineStart, InlineEnd, BlockStart, BlockEnd);
    }

    public override readonly string ToString()
    {
        return $"{InlineStart} {InlineEnd} / {BlockStart} {BlockEnd}";
    }

    public static BoxStrut operator +(BoxStrut left, BoxStrut right)
    {
        return new BoxStrut(
            left.InlineStart + right.InlineStart,
            left.InlineEnd + right.InlineEnd,
            left.BlockStart + right.BlockStart,
            left.BlockEnd + right.BlockEnd);
    }

    public static BoxStrut operator -(BoxStrut left, BoxStrut right)
    {
        return new BoxStrut(
            left.InlineStart - right.InlineStart,
            left.InlineEnd - right.InlineEnd,
            left.BlockStart - right.BlockStart,
            left.BlockEnd - right.BlockEnd);
    }

    public static bool operator ==(BoxStrut left, BoxStrut right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(BoxStrut left, BoxStrut right)
    {
        return !left.Equals(right);
    }
}
