using Std.Html.Dom;
using Std.Html.Editing.Carets;
using Std.Html.Layout.Geometry;

namespace Std.Html.Controls.Messages;

// The content that stays at its place on the screen when the rest of the message changes, for example when an image arrives above it.
internal sealed class ScrollAnchor
{
    // A letter in a text, or an element that counts as a whole
    private readonly DomPosition _position;

    // The place in the control before the change
    public double Top { get; }

    // How far the container was scrolled before the change
    public double ScrollOffset { get; }

    public ScrollAnchor(DomPosition position, double top, double scrollOffset)
    {
        _position = position;
        Top = top;
        ScrollOffset = scrollOffset;
    }

    // The place on a page. The result is null if the page does not display the content anymore.
    public LayoutUnit? FindTop(CaretFinder finder)
    {
        return FindTop(_position, finder);
    }

    public static LayoutUnit? FindTop(DomPosition position, CaretFinder finder)
    {
        return position.Node is Element element
            ? finder.FindArea(element)?.Top
            : finder.Find(new CaretPosition(position))?.PageRect.Top;
    }
}
