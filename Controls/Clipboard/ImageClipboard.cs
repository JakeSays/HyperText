using System.IO;
using Avalonia.Media.Imaging;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Painting.Images;

namespace HyperText.Controls.Clipboard;

// Pictures as pixels on the clipboard, in addition to the HTML
internal static class ImageClipboard
{
    // The address of the image if the content does not consist of anything else, or null
    public static string? FindSingleAddress(ContainerNode content)
    {
        string? address = null;
        foreach (var node in content.Descendants)
        {
            var isText = node is Text text && !string.IsNullOrWhiteSpace(text.Data);
            if (isText || (node is ImageElement && address is not null))
            {
                return null;
            }

            if (node is ImageElement image)
            {
                address = image.GetAttribute(HtmlAttribute.Src);
            }
        }

        return address;
    }

    // The result is null if the image is not available, or if it does not consist of pixels.
    public static Bitmap? CreateBitmap(ImageStore images, string address)
    {
        if (images.EncodePixels(address) is not { } file)
        {
            return null;
        }

        using var stream = new MemoryStream(file);
        return new Bitmap(stream);
    }
}
