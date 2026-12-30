namespace HyperText.Style.Images;

// One of the images that an element can display. The attribute "srcset" lists the same picture in several sizes.
internal sealed class ImageCandidate
{
    private const float UsualDensity = 1;

    // The address as it is in the document
    public string Address { get; }

    // The number of pixels in a row of the image, if the document tells it with "w"
    public int? Width { get; }

    // How many pixels of the image belong to one CSS pixel
    public float Density { get; }

    public ImageCandidate(string address, int? width = null, float? density = null)
    {
        Address = address;
        Width = width;
        Density = density ?? UsualDensity;
    }

    // The density for the size that the image will have on the page
    public ImageCandidate Fit(float displayWidth)
    {
        return Width is { } width
            ? new ImageCandidate(Address, width, width / displayWidth)
            : this;
    }
}
