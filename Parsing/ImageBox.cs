using System;

namespace HyperText.Parsing;

// The space for an image on the page in CSS pixels, which comes from its "sizes" attribute or the
// layout.
internal readonly struct ImageBox
{
    public float Width { get; }

    // Null if only the width is known.
    public float? Height { get; }

    public ObjectFit Fit { get; }

    // The width divided by the height, for candidates whose height is unknown. It comes from the
    // attributes of the element.
    public float? DefaultAspectRatio { get; }

    public ImageBox(float width)
        : this(width, null, ObjectFit.Fill, null)
    {
    }

    public ImageBox(float width, float? height, ObjectFit fit, float? defaultAspectRatio)
    {
        Width = width;
        Height = height;
        Fit = fit;
        DefaultAspectRatio = defaultAspectRatio;
    }

    // The width of the image after it is fitted into the box. The width of the candidate must be
    // known.
    public float GetDisplayedWidth(ImageCandidate candidate)
    {
        var aspectRatio = candidate.Height is { } height
            ? (float?)candidate.Width / height
            : DefaultAspectRatio;
        var scaledWidth = Height * aspectRatio ?? Width;
        switch (Fit)
        {
            case ObjectFit.Fill:
            case ObjectFit.None:
                return Width;
            case ObjectFit.Contain:
            case ObjectFit.ScaleDown:
                return Math.Min(Width, scaledWidth);
            case ObjectFit.Cover:
                return Math.Max(Width, scaledWidth);
            default:
                throw new InvalidOperationException($"The fit {Fit} is unknown.");
        }
    }
}
