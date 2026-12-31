using System.IO;
using Avalonia.Media.Imaging;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Painting.Images;

namespace HyperText.Controls.Clipboard;

// Pictures as pixels on the clipboard, in addition to the HTML
internal static class ImageClipboard
{
    // The URI of the image if the content does not consist of anything else, or null
    public static string? FindSingleUri(ContainerNode content)
    {
        string? uri = null;
        foreach (var node in content.Descendants)
        {
            var isText = node is Text text && !string.IsNullOrWhiteSpace(text.Data);
            if (isText || (node is ImageElement && uri is not null))
            {
                return null;
            }

            if (node is ImageElement image)
            {
                uri = image.GetAttribute(HtmlAttribute.Src);
            }
        }

        return uri;
    }

    // The result is null if the image is not available, or if it does not consist of pixels.
    public static Bitmap? CreateBitmap(ImageStore images, string uri)
    {
        if (images.EncodePixels(uri) is not { } file)
        {
            return null;
        }

        using var stream = new MemoryStream(file);
        return new Bitmap(stream);
    }
}
