using HyperText.Dom.Elements;

namespace HyperText.Dom;

// The creation of copies and parsed markup is not reported, because nobody can observe them yet.
// But a slot also reports the nodes that it had from the start, in the order in which a browser
// inserts the nodes one after another.
internal static class NewSlots
{
    // A copy gets its children first and its shadow tree after that.
    public static void ReportCopies(Node root)
    {
        var node = root;
        while (true)
        {
            if (node is SlotElement slot && (slot.HasAssignedNodes || IsFallback(slot)))
            {
                slot.SignalChange();
            }

            if (node.FirstChild is not null)
            {
                node = node.FirstChild;
                continue;
            }

            // The node and everything below it is done, except for its shadow tree.
            var isShadowTreeDone = false;
            while (true)
            {
                if (!isShadowTreeDone && node is Element { ShadowRoot.FirstChild: { } firstInside })
                {
                    node = firstInside;
                    break;
                }

                if (node == root)
                {
                    return;
                }

                if (node.NextSibling is not null)
                {
                    node = node.NextSibling;
                    break;
                }

                isShadowTreeDone = node.Parent is ShadowRoot;
                node = node.Parent is ShadowRoot shadowRoot
                    ? shadowRoot.Host!
                    : node.Parent!;
            }
        }
    }

    // In markup, the template with the shadow tree comes in front of the children.
    public static void ReportParsedNodes(Node root)
    {
        foreach (var node in new NodesWithShadows(root))
        {
            node.AssignedSlot?.SignalChange();
            if (node is SlotElement slot && IsFallback(slot))
            {
                slot.SignalChange();
            }
        }
    }

    // Whether the slot displays its own children.
    private static bool IsFallback(SlotElement slot)
    {
        return slot.HasChildren && slot.GetRoot() is ShadowRoot;
    }
}
