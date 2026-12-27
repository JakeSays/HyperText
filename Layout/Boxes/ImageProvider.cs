using Std.Html.Dom;

namespace Std.Html.Layout.Boxes;

// Hands out images that the host has loaded. The layout itself never loads anything.
internal class ImageProvider
{
    public static readonly ImageProvider Empty = new();

    // The small picture beside the alternative text of an image
    public virtual ReplacedContent? MissingIcon => null;

    // The content of an element such as "img", or null if there is none yet. If the host does not deliver the image at all, the
    // result is "ReplacedContent.Unavailable", and the element displays its alternative text.
    public virtual ReplacedContent? FindContent(Element element)
    {
        return null;
    }

    // An image of a style sheet, such as the marker of a list
    public virtual ReplacedContent? FindImage(string address)
    {
        return null;
    }
}
