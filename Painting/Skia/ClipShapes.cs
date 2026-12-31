using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Painting.Boxes;

namespace HyperText.Painting.Skia;

// Calculates the visible area of a box that cuts off its content.
internal static class ClipShapes
{
    // The shape and the second limit together
    public static RoundedRect GetArea(this BoxClip clip)
    {
        if (clip.Area is not { } area)
        {
            area = Calculate(clip);
            clip.Area = area;
        }

        return area;
    }

    private static RoundedRect Calculate(BoxClip clip)
    {
        var shape = clip.Border is null
            ? clip.Shape
            : BorderPathPainter.FindInner(clip.Border);
        return clip.Limit is { } limit
            ? new RoundedRect(limit, SkiaPaths.Intersect(shape.CreatePath(), PaintPath.CreateRectangle(limit)))
            : shape;
    }
}
