using System.Collections.Generic;
using System.Text;
using Std.Html.Editing.Images;
using Std.Html.Parsing;

namespace Std.Html.Controls.Messages;

// The text of a message that a control displays next, or of content that becomes a part of it
internal sealed class MessageSource
{
    public string Markup { get; }

    // The pictures that the text refers to by their content ID, and that the host does not know about
    public List<EmbeddedImage> Images { get; }

    // Whether the text contains everything. The original of a reply can be longer than the limits allow.
    public bool IsComplete { get; }

    // The encoding of the text before it became a string, or null if it is not known
    public Encoding? Encoding { get; }

    public MessageSource(string markup, List<EmbeddedImage>? images = null, bool isComplete = true)
    {
        Markup = markup;
        Images = images ?? [];
        IsComplete = isComplete;
    }

    public MessageSource(HtmlDecodeResult result)
        : this(result.Text)
    {
        Encoding = result.Encoding;
    }
}
