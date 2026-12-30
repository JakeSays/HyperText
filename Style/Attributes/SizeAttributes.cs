using HyperText.Dom;
using HyperText.Parsing;

namespace HyperText.Style.Attributes;

// The width and the height of an image in its markup, which is usually also the size of the file.
internal static class SizeAttributes
{
    // The length in CSS pixels, or null if it is missing or depends on the container
    public static float? FindPixels(Element image, HtmlAttribute attribute)
    {
        return HtmlDimensionParser.Parse(image.GetAttribute(attribute), out var length) && length.Unit is HtmlDimensionUnit.Pixels
            ? (float)length.Value
            : null;
    }
}
