using System.Globalization;
using HyperText.Dom;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Images;

// The size of a picture in a message
internal static class ImageSize
{
    private const string WidthProperty = "width";
    private const string HeightProperty = "height";

    // Sets the size in pixels. A missing one follows from the other one and the proportions of the
    // file. Some mail programs only understand the attributes, and in others the style is more
    // important.
    public static void Set(Element image, double? width, double? height)
    {
        var widthText = FindText(width);
        var heightText = FindText(height);
        SetAttribute(image, HtmlAttribute.Width, widthText);
        SetAttribute(image, HtmlAttribute.Height, heightText);
        SetProperty(image, WidthProperty, widthText);
        SetProperty(image, HeightProperty, heightText);
    }

    // The attributes only allow whole pixels, and a picture never disappears completely.
    private static string? FindText(double? size)
    {
        return size is { } value
            ? double.Max(1, double.Round(value)).ToString(CultureInfo.InvariantCulture)
            : null;
    }

    private static void SetAttribute(Element image, HtmlAttribute attribute, string? text)
    {
        if (text is null)
        {
            image.RemoveAttribute(attribute);
        }
        else
        {
            image.SetAttribute(attribute, text);
        }
    }

    private static void SetProperty(Element image, string property, string? text)
    {
        const string Unit = "px";
        var value = text is null
            ? null
            : text + Unit;
        StyleText.Set(image, property, value);
    }
}
