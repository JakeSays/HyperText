using Std.Html.Style;

namespace Std.Html.Layout.Text;

// Gives the layout access to fonts. The part that draws text derives from this class, and so do tests with simple sizes.
internal abstract class FontProvider
{
    public abstract FontMetrics GetMetrics(ComputedStyle style);

    // Turns a part of a text into glyphs. The rest of the text is the context, on which the form of some letters depends.
    public abstract ShapedText Shape(string text, int start, int end, ComputedStyle style, bool isRightToLeft);

    // Remembers glyphs from now on, because the document changes and most of its text stays the same.
    public virtual void KeepShapes()
    {
    }

    // The hyphen at the end of a line that ends within a word. The font may lack the usual character for it.
    public abstract string GetHyphen(ComputedStyle style);

    // The sign for the missing part of a line that is cut off
    public abstract string GetEllipsis(ComputedStyle style);
}
