using System.Numerics;

namespace Std.Html.Painting.Display;

// Moves, scales or rotates the next steps.
internal sealed class TransformStep : PaintStep
{
    public Matrix4x4 Matrix { get; }

    public TransformStep(Matrix4x4 matrix)
    {
        Matrix = matrix;
    }
}
