namespace HyperText.Layout.Loading;

/// <summary>A file that a document refers to. The application decides whether to load it.</summary>
public sealed class ResourceRequest
{
    /// <summary>What the document uses the file for.</summary>
    public ResourceKind Kind { get; }

    /// <summary>
    /// The URI as it is in the document or in a style sheet, for example <c>images/logo.png</c> or
    /// <c>cid:logo@example.com</c>.
    /// </summary>
    public string Uri { get; }

    /// <summary>
    /// The absolute URI for loading the file. For images, it lacks the part after the number sign,
    /// because that does not change the file. If the URI in the document is not valid, both are the
    /// same.
    /// </summary>
    public string ResolvedUri { get; }

    /// <summary>
    /// The width in the document for an image, in pixels, or null if there is none. Images that
    /// only track the reader usually have a width and height of 1.
    /// </summary>
    public double? Width { get; }

    /// <summary>
    /// The height in the document for an image, in pixels, or null if there is none.
    /// </summary>
    public double? Height { get; }

    internal ResourceRequest(ResourceKind kind, string uri, string resolvedUri, double? width = null, double? height = null)
    {
        Kind = kind;
        Uri = uri;
        ResolvedUri = resolvedUri;
        Width = width;
        Height = height;
    }
}
