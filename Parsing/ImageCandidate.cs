namespace HyperText.Parsing;

// One of the images that a "srcset" attribute offers for the same place.
internal sealed class ImageCandidate
{
    public string Url { get; }

    // The width of the image in pixels, or null if the attribute does not contain it.
    public int? Width { get; }

    public int? Height { get; }

    // The number of image pixels for each CSS pixel, or null if the attribute does not contain it.
    public float? Density { get; }

    public ImageCandidate(string url, int? width, int? height, float? density)
    {
        Url = url;
        Width = width;
        Height = height;
        Density = density;
    }
}
