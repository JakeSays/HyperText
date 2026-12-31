using System.Numerics;
using HyperText.Dom.Elements;
using HyperText.Layout.Links;
using HyperText.Painting.Skia;

namespace HyperText.Painting.Pages;

// Finds the link at a point of an image with the attribute "usemap".
internal static class AreaFinder
{
    // The point is relative to the corner of the box, in CSS pixels.
    public static AreaElement? Find(ImageElement image, Vector2 point)
    {
        if (ImageMaps.FindMap(image) is not { } map)
        {
            return null;
        }

        AreaElement? defaultArea = null;
        foreach (var node in map.Descendants)
        {
            if (node is not AreaElement area)
            {
                continue;
            }

            // The rest of the image belongs to this area.
            if (defaultArea is null && ImageMaps.IsDefault(area))
            {
                defaultArea = area;
            }
            else if (ImageMaps.IsDefault(area) || (ImageMaps.CreatePath(area) is { } path && SkiaPaths.Contains(path, point)))
            {
                return area;
            }
        }

        return defaultArea;
    }
}
