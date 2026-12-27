namespace Std.Html.Layout.Boxes;

// The place where the tree builder currently adds boxes. An element with "display: contents" shares it with its parent.
internal sealed class AttachContext
{
    public LayoutContainer Container { get; }

    // The last text or box that is not floating or absolute. Spaces after it can disappear.
    public LayoutNode? Previous { get; private set; }

    public AttachContext(LayoutContainer container)
    {
        Container = container;
    }

    public void Add(LayoutNode node)
    {
        Container.Add(node);
        if (!node.IsFloatingOrAbsolute)
        {
            Previous = node;
        }
    }
}
