using System;

namespace HyperText.Layout.Images;

// An image file of which only the size is known, because the application draws it itself
internal abstract class SizedImage : ContentImage
{
    // The absolute URI, together with the part that selects something in the file
    public string Uri { get; }

    // The application gets the bytes again if the shape of the picture matters.
    public ReadOnlyMemory<byte> File { get; }

    // Whether the image consists of pixels, in contrast to a drawing.
    public abstract bool HasPixels { get; }

    protected SizedImage(string uri, ReadOnlyMemory<byte> file)
    {
        Uri = uri;
        File = file;
    }
}
