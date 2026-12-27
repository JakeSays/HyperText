using Std.Html.Layout.Inline;

namespace Std.Html.Editing.Carets;

// The left or the right edge of a text or box in a line.
internal readonly struct ItemSide
{
    public LineItem Item { get; }

    public bool IsLeft { get; }

    // Whether the edge is where the item starts for a reader.
    public bool IsStart => IsLeft != Item.IsRightToLeft;

    public ItemSide(LineItem item, bool isLeft)
    {
        Item = item;
        IsLeft = isLeft;
    }
}
