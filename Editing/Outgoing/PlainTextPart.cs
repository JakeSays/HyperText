using Std.Html.Dom;

namespace Std.Html.Editing.Outgoing;

// The plain text of a part of a message. Each line ends with a line break.
internal sealed class PlainTextPart
{
    // The element with the signature or with the original, or null for the text of the user
    public Element? Element { get; }

    public string Text { get; }

    public PlainTextPart(Element? element, string text)
    {
        Element = element;
        Text = text;
    }
}
