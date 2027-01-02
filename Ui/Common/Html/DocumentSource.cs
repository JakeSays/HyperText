using System.Collections.Generic;
using System.Text;
using HyperText.Dom;
using HyperText.Editing.Images;
using HyperText.Parsing;

namespace HyperText.Ui.Common.Html;

// The text of a document that a control displays next, or of content that becomes a part of it
internal sealed class DocumentSource
{
    public string Markup { get; }

    // The finished document of the host, which replaces the text, or null
    public Document? Document { get; }

    // What another version of the document has loaded already, or null
    public LoadedFiles? Files { get; }

    // The pictures that the text refers to by their content ID, and that the host does not know
    // about
    public List<EmbeddedImage> Images { get; }

    // Whether the text contains everything. The original of a reply can be longer than the limits
    // allow.
    public bool IsComplete { get; }

    // The encoding of the text before it became a string, or null if it is not known
    public Encoding? Encoding { get; }

    public DocumentSource(string markup, List<EmbeddedImage>? images = null, bool isComplete = true)
    {
        Markup = markup;
        Images = images ?? [];
        IsComplete = isComplete;
    }

    public DocumentSource(Document document, LoadedFiles? files)
        : this("")
    {
        Document = document;
        Files = files;
    }

    public DocumentSource(HtmlDecodeResult result)
        : this(result.Text)
    {
        Encoding = result.Encoding;
    }
}
