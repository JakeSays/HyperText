using System;
using HyperText.Dom;

namespace HyperText.Editing.Carets;

// A place for the caret. Where a line wraps, the end of one line and the start of the next one are
// the same position in the document.
internal readonly struct CaretPosition : IEquatable<CaretPosition>
{
    public DomPosition Position { get; }

    // Whether the caret is at the end of the first of these two lines.
    public bool IsLineEnd { get; }

    public CaretPosition(DomPosition position, bool isLineEnd = false)
    {
        Position = position;
        IsLineEnd = isLineEnd;
    }

    public bool Equals(CaretPosition other)
    {
        return Position == other.Position && IsLineEnd == other.IsLineEnd;
    }

    public override bool Equals(object? obj)
    {
        return obj is CaretPosition other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Position, IsLineEnd);
    }

    public static bool operator ==(CaretPosition left, CaretPosition right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(CaretPosition left, CaretPosition right)
    {
        return !left.Equals(right);
    }
}
