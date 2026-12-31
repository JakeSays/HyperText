namespace HyperText.Parsing;

// The URI in an attribute, which becomes a link in the source view.
internal sealed class SourceViewLink
{
    public string Uri { get; }

    // Whether it belongs to an <a> element. Other URIs are those of images, style sheets and
    // similar files.
    public bool IsAnchor { get; }

    public SourceViewLink(string uri, bool isAnchor)
    {
        Uri = uri;
        IsAnchor = isAnchor;
    }
}
