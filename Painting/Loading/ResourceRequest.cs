namespace HyperText.Painting.Loading;

/// <summary>A file that a document refers to. The application decides whether to load it.</summary>
public sealed class ResourceRequest
{
    /// <summary>What the document uses the file for.</summary>
    public ResourceKind Kind { get; }

    /// <summary>The address exactly as it is in the document, for example <c>cid:logo@example.com</c>.</summary>
    public string Text { get; }

    /// <summary>
    /// The absolute address. It is the same as <see cref="Text" /> if this is relative and the document lacks a base address.
    /// </summary>
    public string Address { get; }

    /// <summary>
    /// The width in the document for an image, in pixels, or null if there is none. Images that only track the reader usually have
    /// a width and height of 1.
    /// </summary>
    public double? Width { get; }

    /// <summary>The height in the document for an image, in pixels, or null if there is none.</summary>
    public double? Height { get; }

    internal ResourceRequest(ResourceKind kind, string text, string address, double? width, double? height)
    {
        Kind = kind;
        Text = text;
        Address = address;
        Width = width;
        Height = height;
    }
}
