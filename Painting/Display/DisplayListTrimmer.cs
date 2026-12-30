using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Display;

// Leaves out everything that is completely outside of an area. A clip alone would only hide it: in a PDF file, somebody could still find and
// copy the text of another page.
internal static class DisplayListTrimmer
{
    public static DisplayList Trim(DisplayList list, PaintRect area)
    {
        var steps = ImmutableArray.CreateBuilder<PaintStep>(list.Steps.Length);
        var outerMatrices = new Stack<Matrix4x4?>();

        // The matrix is null inside of a filter, which can move the colors to any place.
        Matrix4x4? matrix = Matrix4x4.Identity;
        foreach (var step in list.Steps)
        {
            switch (step)
            {
                case TransformStep transform:
                    matrix = transform.Matrix * matrix;
                    break;
                case LayerStep { Filter: not null }:
                    outerMatrices.Push(matrix);
                    matrix = null;
                    break;
                case SaveStep:
                case LayerStep:
                    outerMatrices.Push(matrix);
                    break;
                case RestoreStep:
                    matrix = outerMatrices.Pop();
                    break;
                case DrawingStep drawing when IsOutside(drawing.Bounds, matrix, area):
                case LinkStep link when IsOutside(link.Area, matrix, area):
                    continue;
                default:
                    break;
            }

            steps.Add(step);
        }

        return steps.Count == list.Steps.Length
            ? list
            : new DisplayList(steps.DrainToImmutable(), list.ShapeCount, list.Depth);
    }

    private static bool IsOutside(PaintRect bounds, Matrix4x4? matrix, PaintRect area)
    {
        return matrix is { } usedMatrix && !bounds.Transform(usedMatrix).Intersects(area);
    }
}
