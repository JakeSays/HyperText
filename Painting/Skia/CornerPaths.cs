using HyperText.Layout.Geometry;

namespace HyperText.Painting.Skia;

// Creates the outline of a box whose corners are not simply round.
internal static class CornerPaths
{
    // The same area with a path, if it needs one. The calculation is too slow for every drawing, so
    // this happens when a display list is created.
    public static RoundedRect FixPath(this RoundedRect shape)
    {
        return shape is { Path: null, NeedsPath: true }
            ? new RoundedRect(shape.Rect, CreateOutline(shape))
            : shape;
    }

    public static PaintPath CreatePath(this RoundedRect shape)
    {
        if (shape.Path is not null)
        {
            return shape.Path;
        }

        return shape.NeedsPath
            ? CreateOutline(shape)
            : PaintPath.CreateRounded(shape);
    }

    // In contrast to the function of the layout, Skia keeps the curves.
    private static PaintPath CreateOutline(RoundedRect shape)
    {
        return CornerOutlines.FindMissingAreas(shape) is { } missingAreas && SkiaPaths.Subtract(PaintPath.CreateRectangle(shape.Rect), missingAreas) is { } path
            ? path
            : CornerOutlines.CreateOutline(shape);
    }
}
