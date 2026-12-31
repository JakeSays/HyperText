using HyperText.Dom.Elements;

namespace HyperText.Dom;

// The composed tree contains everything that is displayed: a shadow tree in place of the children
// of its host, and the assigned nodes in place of the content of a slot.
public abstract partial class Node
{
    /// <summary>
    /// The slot that displays this node, or null. Only an element or a text can have one, if it is
    /// the child of an element with a shadow root.
    /// </summary>
    /// <remarks>
    /// The value includes slots in closed shadow roots, which browsers hide from scripts.
    /// </remarks>
    public SlotElement? AssignedSlot => IsSlottable && Parent is Element { ShadowRoot: { } shadowRoot }
        ? shadowRoot.Slots.FindSlot(this)
        : null;

    /// <summary>The nodes that are displayed inside of this one, for use with foreach.</summary>
    public ComposedChildEnumerator ComposedChildren => new(this);

    // The parent or, for a shadow root, its element.
    internal ContainerNode? ParentOrHost => Parent ?? (this as ShadowRoot)?.Host;

    // Whether a slot can display the node.
    internal bool IsSlottable => Kind is NodeKind.Element or NodeKind.Text or NodeKind.CDataSection;

    // Whether the other node is this one or below it, even inside of a shadow tree there.
    internal bool ContainsWithShadows(Node other)
    {
        for (var node = other; node is not null; node = node.ParentOrHost)
        {
            if (node == this)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the node that displays this one.</summary>
    /// <returns>
    /// The slot, the host of the shadow root or the parent. Null for the top of the tree, for a
    /// shadow root itself, and for a node that is not displayed because a shadow root or assigned
    /// nodes replace it.
    /// </returns>
    public ContainerNode? GetComposedParent()
    {
        return Parent switch
        {
            ShadowRoot shadowRoot => shadowRoot.Host,
            Element { ShadowRoot: not null } => AssignedSlot,
            SlotElement { HasAssignedNodes: true } => null,
            _ => Parent,
        };
    }
}
