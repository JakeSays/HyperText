using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Timelines;

// Finds the places of the elements in an SVG image. The layout only has a box for the whole image,
// so the painting code replaces this class.
internal class ShapeMeasurer
{
    public static readonly ShapeMeasurer Empty = new();

    // Returns the smallest rectangle around an element with its lines, relative to the corner of
    // the image's box. An element that the image does not display is an empty rectangle.
    public virtual PhysicalRect Measure(SvgElement element)
    {
        return default;
    }
}
