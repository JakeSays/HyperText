using Std.Html.Dom.Svg;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Filters;

// Moves the pixels of the first input. The colors of the second one tell how far.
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
