using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style;

namespace HyperText.Layout.Boxes;

// Hands out images that the host has loaded. The layout itself never loads anything.
internal class ImageProvider
{
    public static readonly ImageProvider Empty = new();

    // The small picture beside the alternative text of an image
    public virtual ReplacedContent? MissingIcon => null;

    // The small picture in the placeholder of an image
    public virtual ReplacedContent? PlaceholderIcon => null;

    // The content of an element such as "img", or null if there is none yet. If the host does not
    // deliver the image at all, the result is "ReplacedContent.Unavailable", and the element
    // displays its alternative text. If the host only delivers it later, the result is
    // "ReplacedContent.Postponed".
    public virtual ReplacedContent? FindContent(Element element)
    {
        return null;
    }

    // Whether an element such as "object" displays a picture, and not the content inside of its
    // tag.
    public virtual bool HasPicture(Element element)
    {
        return false;
    }

    // Whether the file of an element depends on its width in the layout. Such an image does not
    // have any natural size.
    public virtual bool NeedsLayoutWidth(Element element)
    {
        return false;
    }

    // The same content for an element with this width, in CSS pixels. The provider uses the width
    // again until there is another one.
    public virtual ReplacedContent? FindContent(Element element, float layoutWidth)
    {
        return FindContent(element);
    }

    // An image of a style sheet, such as the marker of a list. The style can demand the pixels as
    // they are in the file.
    public virtual ReplacedContent? FindImage(string uri, ComputedStyle? style = null)
    {
        return null;
    }

    // The same for a value that can also describe the image itself, such as a gradient. The style
    // contains its other colors and the resolution.
    public virtual ReplacedContent? FindImage(CssValue value, ComputedStyle style)
    {
        return null;
    }

    // The boxes of an SVG file with elements that the page uses, such as filters. The result is
    // null if the file is missing or does not contain SVG.
    public virtual LayoutTree? FindDrawing(string uri)
    {
        return null;
    }

    // The page contains an element with these images for the mouse pointer. They should be there
    // before the user moves the mouse over it.
    public virtual void RequestCursors(CssListValue cursors, ComputedStyle style)
    {
    }
}
