namespace HyperText.Layout.Boxes;

// A scroll mark in the group of an element that scrolls
internal sealed class AttachedScrollMark
{
    // The box or inline element of the mark
    public LayoutNode Node { get; }

    // The node that the mark stands for. For the mark of a column, it is the box around all
    // columns.
    public LayoutNode Destination { get; }

    public AttachedScrollMark(LayoutNode node, LayoutNode destination)
    {
        Node = node;
        Destination = destination;
    }
}
