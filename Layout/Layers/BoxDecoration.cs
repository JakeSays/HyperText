using HyperText.Layout.Backgrounds;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Layers;

// What is visible of a box itself: its shadows, its background and its border. An inline element
// has one in each line.
internal sealed class BoxDecoration
{
    public BoxFragment Box { get; }

    public ComputedStyle Style { get; }

    // The place with its border. It can be smaller than the box. For example, it does not contain
    // the captions of a table.
    public BackgroundArea Area { get; }

    // The place of the box, or that of the block with the lines for an inline element
    public PhysicalOffset Offset { get; }

    // The block with the lines of an inline element, or null for all other boxes
    public BoxFragment? Block { get; }

    // The number of the inline element in the items of this block
    public int ItemIndex { get; }

    // The background can be a part of the whole page instead, and a table can have borders that its
    // cells share.
    public bool HasBackground { get; }

    public bool HasBorder { get; }

    // The widths of the borders that a cell shares with others, or null
    public PhysicalStrut? SharedBorders { get; }

    // The place where the border is not visible, because the title of a "fieldset" element is
    // there. It is empty for all other boxes.
    public PhysicalRect BorderGap { get; }

    public BoxDecoration(
        BoxFragment box,
        PhysicalOffset offset,
        BackgroundArea area,
        bool hasBackground,
        bool hasBorder,
        PhysicalStrut? sharedBorders = null,
        PhysicalRect borderGap = default)
    {
        Box = box;
        Style = box.Style;
        Offset = offset;
        Area = area;
        HasBackground = hasBackground;
        HasBorder = hasBorder;
        SharedBorders = sharedBorders;
        BorderGap = borderGap;
    }

    // The part of an inline element in one line. The style is that of the line, which can differ in
    // the first one.
    public BoxDecoration(BoxFragment block, int itemIndex, PhysicalOffset blockOffset, BackgroundArea area)
    {
        var item = block.Lines[itemIndex];
        Box = item.Box!;
        Style = item.Style;
        Block = block;
        ItemIndex = itemIndex;
        Offset = blockOffset;
        Area = area;
        HasBackground = true;
        HasBorder = true;
    }
}
