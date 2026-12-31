using HyperText.Layout.Geometry;

namespace HyperText.Layout.Text;

// The hyphen at the end of a line that ends within a word. The text of the document does not
// contain it.
internal sealed class Hyphen
{
    public string Text { get; }

    public ShapedText Shape { get; }

    public LayoutUnit InlineSize => Shape.SnappedWidth.ClampNegativeToZero();

    public Hyphen(string text, ShapedText shape)
    {
        Text = text;
        Shape = shape;
    }
}
