using Std.Html.Layout.Geometry;
using Std.Html.Painting.Fonts;
using Std.Html.Style;

namespace Std.Html.Painting.Text;

// An element that draws a line at its text and at that of its descendants. The line has the same height everywhere, so its
// place depends on this element instead of the text.
internal readonly struct DecoratingBox
{
    // The place of the content of the element in the block
    public PhysicalOffset Offset { get; }

    public SizedFont Font { get; }

    // The size of the font in the style, without rounding
    public float FontSize { get; }

    public DecoratingBox(PhysicalOffset offset, ComputedStyle style, SkiaFontProvider fonts)
    {
        Offset = offset;
        Font = fonts.GetFont(style.Font).Primary;
        FontSize = style.Font.FontSize;
    }
}
