using System.Numerics;

namespace HyperText.Painting.Svg;

// What the drawing of a shape depends on besides the shape itself.
internal sealed class SvgPaintContext
{
    public static readonly SvgPaintContext Default = new(null, false, false);

    // For the content of the element "clipPath". Only the outlines of the shapes matter there, so
    // all of them are black.
    public static readonly SvgPaintContext ClipShapes = new(null, true, false);

    // For the content of the element "mask". Its colors can be proportional to the light.
    public static readonly SvgPaintContext Mask = new(null, false, true);

    // The colors of the element that displays a symbol, or null outside of one
    public SvgContextPaints? Paints { get; }

    public bool HasOnlyShapes { get; }

    public bool IsMask { get; }

    private SvgPaintContext(SvgContextPaints? paints, bool hasOnlyShapes, bool isMask)
    {
        Paints = paints;
        HasOnlyShapes = hasOnlyShapes;
        IsMask = isMask;
    }

    public SvgPaintContext WithPaints(SvgContextPaints? paints)
    {
        return new SvgPaintContext(paints, HasOnlyShapes, IsMask);
    }

    // For the content of an element with this transformation
    public SvgPaintContext Enter(Matrix3x2 transform)
    {
        return Paints is null || transform.IsIdentity
            ? this
            : WithPaints(Paints.Enter(transform));
    }
}
