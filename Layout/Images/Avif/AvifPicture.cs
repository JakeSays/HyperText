using System;
using System.Collections.Immutable;
using System.Drawing;

namespace HyperText.Layout.Images.Avif;

// Everything that is necessary to decode the picture or the animation of an AVIF file
internal sealed class AvifPicture
{
    public PictureSource Colors { get; }

    // The transparency, or null for an opaque picture
    public PictureSource? Alpha { get; }

    // Whether the colors are already darker where the picture is transparent
    public bool IsPremultiplied { get; }

    // What the colors mean, or null if only the coded picture contains this
    public ColorDescription? ColorDescription { get; }

    // The place of the ICC profile in the file, or null
    public Range? ColorProfile { get; }

    // The brightest light in the picture, in candela per square meter, or 0 if it is unknown
    public int PeakBrightness { get; }

    // Only for pictures that are too bright for a usual screen
    public GainMapPicture? GainMap { get; }

    // Properties with a visible part, a rotation or a mirror, in the order in which they apply
    public ImmutableArray<ItemProperties> Transformations { get; }

    // How long each picture is visible. The list is empty for a still picture.
    public ImmutableArray<TimeSpan> Durations { get; }

    // How often the animation plays, or null if it never ends
    public int? LoopCount { get; }

    public AvifPicture(
        PictureSource colors,
        PictureSource? alpha,
        bool isPremultiplied,
        ColorDescription? colorDescription,
        Range? colorProfile,
        int peakBrightness,
        GainMapPicture? gainMap,
        ImmutableArray<ItemProperties> transformations,
        ImmutableArray<TimeSpan> durations,
        int? loopCount)
    {
        Colors = colors;
        Alpha = alpha;
        IsPremultiplied = isPremultiplied;
        ColorDescription = colorDescription;
        ColorProfile = colorProfile;
        PeakBrightness = peakBrightness;
        GainMap = gainMap;
        Transformations = transformations;
        Durations = durations;
        LoopCount = loopCount;
    }

    // The direction of the pixels in the file. A page can ignore it, but only if the file does not
    // combine several steps.
    public PixelOrigin FindOrigin()
    {
        ItemProperties? result = null;
        foreach (var transformation in Transformations)
        {
            if (!transformation.HasTransformation)
            {
                continue;
            }

            if (result is not null)
            {
                return PixelOrigin.TopLeft;
            }

            result = transformation;
        }

        return result?.Origin ?? PixelOrigin.TopLeft;
    }

    // The size of the picture after all steps
    public Size FindSize()
    {
        var size = new Size(Colors.Width, Colors.Height);
        foreach (var transformation in Transformations)
        {
            size = transformation.Aperture?.FindSize(size) ?? size;
            if (PictureDirection.SwapsSides(transformation.Origin))
            {
                size = new Size(size.Height, size.Width);
            }
        }

        return size;
    }
}
