using System;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Display;

// An image or a gradient that repeats in both directions.
internal sealed class PatternFill : PaintFill
{
    // The image, or null if the pattern consists of a gradient.
    public PaintImage? Image { get; }

    public GradientFill? Gradient { get; }

    // The place of one of the repetitions
    public PaintRect Tile { get; }

    // The distance from one repetition to the next one
    public Vector2 Distance { get; }

    // Whether enlarged pixels keep their sharp edges.
    public bool IsPixelated { get; }

    // The part of the image or gradient that repeats, in its own pixels, or null for all of it. In
    // that case, a gradient has the size of a tile.
    public PaintRect? Source { get; }

    public override DisplayList? Drawing => Image?.Drawing;

    public PatternFill(PaintImage? image, GradientFill? gradient, PaintRect tile, Vector2 distance, bool isPixelated, PaintRect? source = null)
    {
        if (image is null == gradient is null)
        {
            throw new ArgumentException("The pattern needs either an image or a gradient.", nameof(image));
        }

        Image = image;
        Gradient = gradient;
        Tile = tile;
        Distance = distance;
        IsPixelated = isPixelated;
        Source = source;
    }
}
