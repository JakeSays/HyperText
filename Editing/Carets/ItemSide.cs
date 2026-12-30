using HyperText.Layout.Inline;

namespace HyperText.Editing.Carets;

// The left or the right edge of a text or box in a line.
internal readonly struct ItemSide
{
    public LineItem Item { get; }

    public bool IsLeft { get; }

    // Whether the item starts at this edge for a reader.
    public bool IsStart => IsLeft != Item.IsRightToLeft;

    public ItemSide(LineItem item, bool isLeft)
    {
        Item = item;
        IsLeft = isLeft;
    }
}
