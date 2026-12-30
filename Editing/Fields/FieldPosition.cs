using System;

namespace HyperText.Editing.Fields;

// A place between two characters of a text field
internal readonly struct FieldPosition : IEquatable<FieldPosition>
{
    // The number of characters before the place
    public int Offset { get; }

    // The end of a wrapped line and the start of the next one are the same place in the text.
    public bool IsLineEnd { get; }

    public FieldPosition(int offset, bool isLineEnd = false)
    {
        Offset = offset;
        IsLineEnd = isLineEnd;
    }

    public bool Equals(FieldPosition other)
    {
        return Offset == other.Offset && IsLineEnd == other.IsLineEnd;
    }

    public override bool Equals(object? obj)
    {
        return obj is FieldPosition other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Offset, IsLineEnd);
    }

    public static bool operator ==(FieldPosition left, FieldPosition right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(FieldPosition left, FieldPosition right)
    {
        return !left.Equals(right);
    }
}
