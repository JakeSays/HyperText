using System.Numerics;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Moves, scales or flips the pixels.
internal sealed class MatrixFilter : PaintFilter
{
    public Matrix3x2 Matrix { get; }

    public MatrixFilter(PaintFilter? input, Matrix3x2 matrix)
        : base([input], null)
    {
        Matrix = matrix;
    }

    protected override PaintRect Extend(PaintRect source)
    {
        return source.Transform(Matrix);
    }
}
