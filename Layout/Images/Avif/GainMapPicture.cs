namespace HyperText.Layout.Images.Avif;

// The second picture of an HDR file, whose numbers turn the main picture into the one for a usual
// screen
internal sealed class GainMapPicture
{
    public GainMap Map { get; }

    public PictureSource Source { get; }

    // What the samples mean, or null if only the coded picture contains this
    public ColorDescription? ColorDescription { get; }

    // The properties of the variant for a usual screen
    public ItemProperties OtherProperties { get; }

    public GainMapPicture(GainMap map, PictureSource source, ColorDescription? colorDescription, ItemProperties otherProperties)
    {
        Map = map;
        Source = source;
        ColorDescription = colorDescription;
        OtherProperties = otherProperties;
    }
}
