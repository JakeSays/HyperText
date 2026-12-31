using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Snapping;

namespace HyperText.Layout.Scrolling;

// The scroll position and the limits of the page itself
internal static class WindowScrolling
{
    // The result is null on paper, where nobody can scroll. The page depends on the position of the
    // window from now on.
    public static ScrollState? CreateState(LayoutTree tree)
    {
        if (tree.IsPrint || tree.Root.LastResult?.Box is not { } page)
        {
            return null;
        }

        tree.FollowsWindow = true;
        var visibleArea = new PhysicalRect(default, tree.WindowSize);
        var contentArea = new PhysicalRect(default, tree.MeasureOverflow(page));
        var preferredArea = FindRootBox(tree) is { } root
            ? SnapUpdater.FindPreferredArea(root, visibleArea)
            : visibleArea;
        return new ScrollState(visibleArea, preferredArea, contentArea, tree.WindowPosition);
    }

    // The root element has the properties for the scrolling of the page.
    public static LayoutBox? FindRootBox(LayoutTree tree)
    {
        foreach (var child in tree.Root.Children)
        {
            if (child is LayoutBox { IsDocumentElement: true } box)
            {
                return box;
            }
        }

        return null;
    }
}
