namespace HyperText.Parsing;

// The address in an attribute, which becomes a link in the source view.
internal sealed class SourceViewLink
{
    public string Address { get; }

    // Whether it belongs to an <a> element. Other addresses are those of images, style sheets and similar files.
    public bool IsAnchor { get; }

    public SourceViewLink(string address, bool isAnchor)
    {
        Address = address;
        IsAnchor = isAnchor;
    }
}
