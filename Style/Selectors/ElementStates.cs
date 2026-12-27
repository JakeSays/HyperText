using Std.Html.Dom;

namespace Std.Html.Style.Selectors;

// Which element the mouse points at, and which one it presses. The viewer changes this.
internal sealed class ElementStates
{
    public Element? HoveredElement { get; set; }

    public Element? ActiveElement { get; set; }

    // An element also has the state if one of its descendants does.
    public static bool Includes(Element element, Element? target)
    {
        for (Node? node = target; node is not null; node = node.GetComposedParent())
        {
            if (node == element)
            {
                return true;
            }
        }

        return false;
    }
}
