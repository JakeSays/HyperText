using HyperText.Layout.Blocks;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Forms;

// What a block does differently because it is a form field or a part of one. The derived classes
// know the size of a field that does not depend on its content.
internal class FieldTraits
{
    // Whether an empty block is as high as one with a text.
    public bool KeepsLineIfEmpty { get; set; }

    // Where the content is if the field is higher, or null if the style decides.
    public ContentAlignment? Alignment { get; set; }

    // The hint in an empty text field. It is in the same place as the text, not below it.
    public LayoutBlock? Placeholder { get; set; }

    // Where the button of a slider is in its track, from 0 to 1.
    public double? ThumbPosition { get; set; }

    // Whether the block does not have a baseline, even if something inside has one.
    public bool HidesBaseline { get; set; }

    // Whether the text in the block still defines the baseline if the block can scroll. In all
    // other blocks, it does not.
    public bool KeepsBaseline { get; set; }

    // What stands on the baseline of the line if nothing in the field has a baseline
    public BaselineEdge BaselineEdge { get; set; }

    // The width of the content, or an indefinite one if it depends on the content.
    public virtual LayoutUnit FindInlineSize(LayoutBlock box)
    {
        return LayoutUnit.Indefinite;
    }

    // The same for the height. Some fields can only compute it after the layout of their children.
    public virtual LayoutUnit FindBlockSize(LayoutBlock box, bool hasChildSizes)
    {
        return LayoutUnit.Indefinite;
    }
}
