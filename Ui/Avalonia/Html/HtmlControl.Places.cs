using System;
using Avalonia;
using HyperText.Dom;
using HyperText.Ui.Avalonia.Hosting;

namespace HyperText.Ui.Avalonia.Html;

// Where the elements of the document are
public abstract partial class HtmlControl
{
    /// <summary>
    /// Finds the place of an element, for example to display something beside it.
    /// </summary>
    /// <param name="element">
    /// An element of the <see cref="Document" />. Its place includes its padding and its border,
    /// but not its margin.
    /// </param>
    /// <returns>
    /// The smallest rectangle around the element, relative to the control. It is null if the
    /// element does not have a box, for example because of <c>display: none</c>.
    /// </returns>
    public Rect? FindBounds(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return Controller.FindBounds(element) is { } bounds
            ? ToolkitConverter.Convert(bounds)
            : null;
    }

    /// <summary>Finds the element at a point, like a click with the mouse.</summary>
    /// <param name="point">The point, relative to the control.</param>
    /// <returns>
    /// The innermost element at the top, or null if the point is outside the control. Where the
    /// document is empty, this is its root element.
    /// </returns>
    public Element? FindElement(Point point)
    {
        return Controller.FindElement(ToolkitConverter.Convert(point));
    }

    /// <summary>
    /// Scrolls until an element is at the top of the visible part, like a link to this element.
    /// </summary>
    /// <param name="element">An element of the <see cref="Document" />.</param>
    public void ScrollTo(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        Controller.ScrollTo(element);
    }
}
