using HyperText.Dom;

namespace HyperText.Style.Selectors;

// The scroll button or mark with the focus. No element has the focus then.
internal sealed class PartFocus
{
    public StyleTarget Part { get; }

    // The group of a mark, or null for a button
    public StyleTarget? Group { get; }

    // The element that scrolls. It matches ":focus-within", and so do the elements around it.
    public Element Owner { get; }

    // Whether the focus is there because of the keyboard.
    public bool IsVisible { get; }

    public PartFocus(StyleTarget part, StyleTarget? group, Element owner, bool isVisible)
    {
        Part = part;
        Group = group;
        Owner = owner;
        IsVisible = isVisible;
    }
}
