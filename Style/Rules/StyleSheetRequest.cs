namespace HyperText.Style.Rules;

// A style sheet that a document needs, and that the host has not added yet.
internal sealed class StyleSheetRequest
{
    // The URI as it is in the document or in the style sheet with the import
    public string Uri { get; }

    // The absolute URI
    public string ResolvedUri { get; }

    public StyleSheetRequest(string uri, string resolvedUri)
    {
        Uri = uri;
        ResolvedUri = resolvedUri;
    }
}
