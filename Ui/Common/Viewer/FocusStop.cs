using HyperText.Dom;
using HyperText.Layout.ScrollMarks;
using HyperText.Style;

namespace HyperText.Ui.Common.Viewer;

// A place that the Tab key goes to: an element, or one of the scroll buttons and marks that belong
// to it
internal sealed class FocusStop
{
    public StyleTarget Target { get; }

    // The group of a scroll mark, or null
    public ScrollMarkList? Group { get; }

    // The element that decides about the place in the document. Scroll buttons and marks are
    // directly before the element that scrolls.
    public Element Place => Group?.Key.Element ?? Target.Element;

    // Elements with a number above zero come first.
    public int Number { get; }

    public FocusStop(Element element, int number)
    {
        Target = new StyleTarget(element);
        Number = number;
    }

    // A scroll button or a scroll mark. These always have the usual order.
    public FocusStop(StyleTarget part, ScrollMarkList? group = null)
    {
        Target = part;
        Group = group;
    }
}
