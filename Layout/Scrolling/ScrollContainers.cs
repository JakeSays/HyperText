using HyperText.Layout.Boxes;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Scrolling;

// Which boxes move together when the user scrolls
internal static class ScrollContainers
{
    // The box or element that a node moves with. The scroll containers between an absolute box and
    // the box that it relates to do not move it.
    public static LayoutContainer? FindContainingNode(LayoutNode node)
    {
        var container = node.Parent;
        if (node is not LayoutBox { IsAbsolute: true } box)
        {
            return container;
        }

        while (container is not null)
        {
            var isContainer = box.Style.IsFixed
                ? container.ContainsFixedBoxes
                : container.ContainsAbsoluteBoxes;
            if (isContainer || container.Parent is null)
            {
                // Everything else relates to the page.
                break;
            }

            container = container.Parent;
        }

        return container;
    }
}
