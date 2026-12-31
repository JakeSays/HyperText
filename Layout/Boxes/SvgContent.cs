using HyperText.Dom.Svg;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Boxes;

// Finds the natural size of an SVG image. The rest of the layout happens in the coordinates of the
// image.
internal static class SvgContent
{
    // The attributes for the size are optional. The view box still provides a ratio then. The URI
    // of a file can select a part with another view box.
    public static ReplacedContent Create(StyleEngine styles, SvgRootElement element, ComputedStyle style, SvgView? part = null)
    {
        var width = FindSize(styles, element, style, "width");
        var height = FindSize(styles, element, style, "height");
        if (width is > 0 && height is > 0)
        {
            return new ReplacedContent(width, height);
        }

        return (part?.ViewBox ?? element.ViewBox) is { Width: > 0, Height: > 0 } viewBox
            ? new ReplacedContent(width, height, (float)viewBox.Width, (float)viewBox.Height)
            : new ReplacedContent(width, height, 0, 0);
    }

    // The size in CSS pixels, or null if it depends on the container
    private static float? FindSize(StyleEngine styles, SvgRootElement element, ComputedStyle style, string attribute)
    {
        if (element.GetAttributeWithNamespace(null, attribute) is not { } text
            || styles.ReadSvgLength(element, style, text) is not { HasPercentage: false } length)
        {
            return null;
        }

        return float.Max(0, length.ToSingle(0) / style.EffectiveZoom);
    }
}
