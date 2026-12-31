using System;

namespace HyperText.Layout.Inline;

// A place in the content of a block. The number of the item is necessary because several items can
// be at the same character.
internal readonly struct InlinePosition : IEquatable<InlinePosition>
{
    public int Item { get; }

    public int Text { get; }

    public bool IsStart => Item == 0 && Text == 0;

    public InlinePosition(int item, int text)
    {
        Item = item;
        Text = text;
    }

    // Whether neither the item nor the character is before those of the other position.
    public bool IsAtOrAfter(InlinePosition other)
    {
        return Item >= other.Item && Text >= other.Text;
    }

    public bool Equals(InlinePosition other)
    {
        return Item == other.Item && Text == other.Text;
    }

    public override bool Equals(object? obj)
    {
        return obj is InlinePosition other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Item, Text);
    }

    public override string ToString()
    {
        return $"{Item}:{Text}";
    }

    public static bool operator ==(InlinePosition left, InlinePosition right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(InlinePosition left, InlinePosition right)
    {
        return !left.Equals(right);
    }
}
