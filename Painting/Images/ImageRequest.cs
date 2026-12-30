namespace HyperText.Painting.Images;

// An image that a document needs, and that the host has not delivered yet.
internal sealed class ImageRequest
{
    // The address as it is in the document
    public string Text { get; }

    // The absolute address
    public string Address { get; }

    // The size in CSS pixels that the document defines, if there is one. Tracking images usually have a width of 1.
    public float? Width { get; }

    public float? Height { get; }

    public ImageRequest(string text, string address, float? width, float? height)
    {
        Text = text;
        Address = address;
        Width = width;
        Height = height;
    }
}
