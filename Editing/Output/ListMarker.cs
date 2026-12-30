using HyperText.Dom.Elements;

namespace HyperText.Editing.Output;

// An item of a list around a paragraph
internal readonly struct ListMarker
{
    public ListItemElement Item { get; }

    // Whether the bullet or number is beside this paragraph.
    public bool IsVisible { get; }

    public ListMarker(ListItemElement item, bool isVisible)
    {
        Item = item;
        IsVisible = isVisible;
    }
}
