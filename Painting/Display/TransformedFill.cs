using System.Numerics;

namespace HyperText.Painting.Display;

// A gradient or a pattern in a coordinate system of its own.
internal sealed class TransformedFill : PaintFill
{
    public PaintFill Fill { get; }

    // From the coordinates of the fill to those of the shape
    public Matrix3x2 Matrix { get; }

    public override DisplayList? Drawing => Fill.Drawing;

    public TransformedFill(PaintFill fill, Matrix3x2 matrix)
    {
        Fill = fill;
        Matrix = matrix;
    }
}
