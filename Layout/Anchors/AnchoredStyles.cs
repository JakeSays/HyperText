using HyperText.Dom;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Anchors;

// Passes the places beside anchors to the style engine, because children can inherit them.
internal static class AnchoredStyles
{
    // The result is true if another layout is necessary, because styles change after the last one,
    // or because anchors have moved.
    public static bool Update(LayoutTree tree)
    {
        var hasChanged = tree.MovedAnchorBoxes.Count > 0;
        foreach (var box in tree.AnchoredBoxes)
        {
            hasChanged |= box is { PseudoElement: null, Source: Element element } && tree.Engine.ChangePosition(element, box.Style);
        }

        tree.AnchoredBoxes.Clear();
        return hasChanged;
    }
}
