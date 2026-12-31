using HyperText.Layout.Boxes;
using HyperText.Layout.Decorations;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Layers;

// A visible text in a line, with everything that its drawing depends on
internal sealed class LineText
{
    public LineItem Item { get; }

    public ComputedStyle Style => Item.Style;

    public ShapedText Shape { get; }

    // The block with the line, and the number of the text in the items of the block
    public BoxFragment Block { get; }

    public int ItemIndex { get; }

    public PhysicalOffset BlockOffset { get; }

    public TextPosition Position { get; }

    // The elements that draw lines at the text, one for each decoration of the style
    public DecoratingBox[] Boxes { get; }

    // The characters of the whole block
    public string BlockText => ((LayoutBlock)Block.Node).InlineContent.Text;

    public LineText(
        LineItem item,
        ShapedText shape,
        BoxFragment block,
        int itemIndex,
        PhysicalOffset blockOffset,
        TextPosition position,
        DecoratingBox[] boxes)
    {
        Item = item;
        Shape = shape;
        Block = block;
        ItemIndex = itemIndex;
        BlockOffset = blockOffset;
        Position = position;
        Boxes = boxes;
    }
}
