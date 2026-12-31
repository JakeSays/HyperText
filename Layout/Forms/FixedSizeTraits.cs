using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Forms;

// The size of a field that always is the same, for example of a check box. An indefinite size
// depends on the content.
internal sealed class FixedSizeTraits : FieldTraits
{
    private readonly LayoutUnit _width;
    private readonly LayoutUnit _height;

    public FixedSizeTraits(LayoutUnit width, LayoutUnit height)
    {
        _width = width;
        _height = height;
    }

    public override LayoutUnit FindInlineSize(LayoutBlock box)
    {
        return box.Style.Text.WritingMode is CssValueKeyword.HorizontalTb
            ? _width
            : _height;
    }

    public override LayoutUnit FindBlockSize(LayoutBlock box, bool hasChildSizes)
    {
        return box.Style.Text.WritingMode is CssValueKeyword.HorizontalTb
            ? _height
            : _width;
    }
}
