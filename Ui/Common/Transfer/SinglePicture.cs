using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Ui.Common.Transfer;

// Recognizes copied content that only consists of a picture.
internal static class SinglePicture
{
    // The URI of the picture, or null if the content also has a text or another picture
    public static string? FindUri(ContainerNode content)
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
}
