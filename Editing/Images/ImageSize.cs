using System.Globalization;
using Std.Html.Dom;
using Std.Html.Editing.Formats;

namespace Std.Html.Editing.Images;

// The size of a picture in a message
internal static class ImageSize
{
    private const string WidthProperty = "width";
    private const string HeightProperty = "height";

    // Sets the size in pixels. A missing one follows from the other one and the proportions of the file. Some mail programs only
    // understand the attributes, and in others the style is more important.
    public static void Set(Element image, double? width, double? height)
    {
        Set(image, HtmlAttribute.Width, WidthProperty, width);
        Set(image, HtmlAttribute.Height, HeightProperty, height);
    }

    private static void Set(Element image, HtmlAttribute attribute, string property, double? size)
    {
        if (size is null)
        {
            image.RemoveAttribute(attribute);
            StyleText.Set(image, property, null);
            return;
        }

        // The attributes only allow whole pixels, and a picture never disappears completely.
        var text = double.Max(1, double.Round(size.Value)).ToString(CultureInfo.InvariantCulture);
        image.SetAttribute(attribute, text);
        StyleText.Set(image, property, text + "px");
    }
}
