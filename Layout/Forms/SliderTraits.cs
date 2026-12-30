using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Forms;

// The length of a slider. Its thickness depends on the button in it.
internal sealed class SliderTraits : FieldTraits
{
    public override LayoutUnit FindInlineSize(LayoutBlock box)
    {
        return LayoutUnit.FromPixels(ThemeSizes.SliderLength * box.Style.EffectiveZoom);
    }
}
