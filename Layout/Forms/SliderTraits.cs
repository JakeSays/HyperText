using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Forms;

// The length of a slider. Its thickness depends on the button in it.
internal sealed class SliderTraits : FieldTraits
{
    public override LayoutUnit FindInlineSize(LayoutBlock box)
    {
        return LayoutUnit.FromPixels(ThemeSizes.SliderLength * box.Style.EffectiveZoom);
    }
}
