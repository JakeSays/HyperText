using System.Numerics;
using HyperText.Painting.Display;

namespace HyperText.Painting.Planes;

// A part of the drawing that is on one plane in space
internal sealed class RecordedPlane
{
    public DisplayList Content { get; }

    // From the plane to that of the container
    public Matrix4x4 Matrix { get; }

    // The place in the usual order of drawing. This matters if two planes are at the same depth.
    public int Order { get; }

    public RecordedPlane(DisplayList content, Matrix4x4 matrix, int order)
    {
        Content = content;
        Matrix = matrix;
        Order = order;
    }
}
