using System.Collections.Generic;

namespace HyperText.Layout.Boxes;

// The scroll buttons, scroll marks and the group of marks that an element creates. All of them are
// beside its box or somewhere else in the tree, so the node of the element remembers them for an
// update that keeps this node.
internal sealed class ScrollParts
{
    // The mark for the element itself. It is in the group of an element around this one, if there
    // is one.
    public LayoutNode? Mark { get; set; }

    // The marks for the columns, in their order
    public List<LayoutNode> ColumnMarks { get; } = [];

    // The box with the marks of the content
    public LayoutBlock? Group { get; set; }

    // The marks in this box, in their order
    public List<AttachedScrollMark> GroupMarks { get; } = [];

    public List<LayoutNode> Buttons { get; } = [];
}
