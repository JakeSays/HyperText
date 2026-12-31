using System.Collections.Immutable;

namespace HyperText.Layout.Images.Avif;

// A coded picture, which can be a part of a larger one. For an animation, it consists of several
// pictures.
internal sealed class PictureTile
{
    public int Width { get; }

    public int Height { get; }

    public ImmutableArray<PictureSample> Samples { get; }

    public int OperatingPoint { get; }

    // The number of the layer to display, or null for the best one
    public int? Layer { get; }

    public PictureTile(int width, int height, ImmutableArray<PictureSample> samples, int operatingPoint, int? layer)
    {
        Width = width;
        Height = height;
        Samples = samples;
        OperatingPoint = operatingPoint;
        Layer = layer;
    }
}
