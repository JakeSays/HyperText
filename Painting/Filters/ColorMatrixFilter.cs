using System.Collections.Immutable;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Filters;

// Calculates each channel of a color from all of them.
internal sealed class ColorMatrixFilter : PaintFilter
{
    // The index of the number that is added to the opacity
    private const int OpacityOffset = 19;

    // Four rows for the results red, green, blue and opacity. Each row has four factors, and a
    // number that is added.
    public ImmutableArray<float> Matrix { get; }

    public ColorMatrixFilter(PaintFilter? input, ImmutableArray<float> matrix, PaintRect? area = null)
        : base([input], area, matrix[OpacityOffset] > 0)
    {
        Matrix = matrix;
    }
}
