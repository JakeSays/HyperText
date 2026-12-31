using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Filters;

// Moves the pixels of the first input. The distance comes from the colors of the second one.
internal sealed class DisplacementFilter : PaintFilter
{
    public SvgColorChannel HorizontalChannel { get; }

    public SvgColorChannel VerticalChannel { get; }

    // The distance for the largest value of a channel
    public float Scale { get; }

    public DisplacementFilter(
        PaintFilter? input,
        PaintFilter? displacement,
        SvgColorChannel horizontalChannel,
        SvgColorChannel verticalChannel,
        float scale,
        PaintRect? area)
        : base([input, displacement], area)
    {
        HorizontalChannel = horizontalChannel;
        VerticalChannel = verticalChannel;
        Scale = scale;
    }
}
