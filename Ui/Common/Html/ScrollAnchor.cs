using HyperText.Dom;

namespace HyperText.Ui.Common.Html;

// The content that stays at its place on the screen when the rest of the message changes, for
// example when an image arrives above it.
internal sealed class ScrollAnchor
{
    // A letter in a text, or an element that counts as a whole
    public DomPosition Position { get; }

    // The place in the control before the change
    public double Top { get; }

    // How far the container was scrolled before the change
    public double ScrollOffset { get; }

    public ScrollAnchor(DomPosition position, double top, double scrollOffset)
    {
        Position = position;
        Top = top;
        ScrollOffset = scrollOffset;
    }
}
