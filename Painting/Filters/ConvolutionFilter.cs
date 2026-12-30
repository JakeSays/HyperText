using System.Collections.Immutable;
using HyperText.Dom.Svg;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Mixes each pixel with its neighbors.
internal sealed class ConvolutionFilter : PaintFilter
{
    // The number of columns and rows
    public int Width { get; }

    public int Height { get; }

    // The factors of the neighbors, row after row
    public ImmutableArray<float> Kernel { get; }

    // The result is multiplied by this.
    public float Gain { get; }

    // This is added to the result.
    public float Bias { get; }

    // The place of the pixel itself among its neighbors
    public int TargetX { get; }

    public int TargetY { get; }

    // What is outside of the input
    public SvgEdgeMode EdgeMode { get; }

    // Whether the opacity does not change.
    public bool PreservesAlpha { get; }

    public ConvolutionFilter(
        PaintFilter? input,
        int width,
        int height,
        ImmutableArray<float> kernel,
        float gain,
        float bias,
        int targetX,
        int targetY,
        SvgEdgeMode edgeMode,
        bool preservesAlpha,
        PaintRect? area)
        : base([input], area, bias > 0)
    {
        Width = width;
        Height = height;
        Kernel = kernel;
        Gain = gain;
        Bias = bias;
        TargetX = targetX;
        TargetY = targetY;
        EdgeMode = edgeMode;
        PreservesAlpha = preservesAlpha;
    }
}
