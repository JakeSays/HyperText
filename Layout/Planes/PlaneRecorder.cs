using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Planes;

// Collects what is on several planes in the same space. At the end, the planes that are closer to
// the user cover the others. Derived classes contain the content of the planes.
internal abstract class PlaneRecorder
{
    private readonly int _maximumPlaneCount;

    // The matrices of the planes that are complete. The index of a plane is also its place in the
    // usual order of drawing, which matters if two planes are at the same depth.
    private readonly List<Matrix4x4> _planes = [];

    // From the current plane to that of the container
    public Matrix4x4 Matrix { get; private set; }

    protected PlaneRecorder(Matrix4x4 matrix, int maximumPlaneCount)
    {
        Matrix = matrix;
        _maximumPlaneCount = maximumPlaneCount;
    }

    // Everything that follows is on another plane.
    public void ChangePlane(Matrix4x4 matrix)
    {
        FinishPlane();
        Matrix = matrix;
        StartContent();
    }

    // Adds all planes in the order of their depth. If there are too many, their usual order
    // remains.
    public void Finish()
    {
        FinishPlane();
        if (_planes.Count < 2 || _planes.Count > _maximumPlaneCount)
        {
            for (var i = 0; i < _planes.Count; i++)
            {
                AddContent(i, PlaneTransform.Flatten(_planes[i]), null);
            }

            return;
        }

        var polygons = new List<PlanePolygon>(_planes.Count);
        for (var i = 0; i < _planes.Count; i++)
        {
            if (PlanePolygon.Create(i, _planes[i], Measure(i)) is { } polygon)
            {
                polygons.Add(polygon);
            }
        }

        foreach (var polygon in PolygonSorter.CutAndSortPolygons(polygons, _maximumPlaneCount))
        {
            var corners = polygon.IsPart
                ? polygon.FindCorners()
                : null;
            AddContent(polygon.PlaneIndex, PlaneTransform.Flatten(_planes[polygon.PlaneIndex]), corners);
        }
    }

    // Moves everything since the start of the current plane into the content of a new plane. The
    // result is false if the current plane is empty.
    protected abstract bool SeparateContent();

    // The next content belongs to another plane.
    protected abstract void StartContent();

    // The area of the content on its plane
    protected abstract PaintRect Measure(int planeIndex);

    // Adds the content of a plane to the finished drawing. The corners limit it to a part of the
    // plane, and are null for the whole plane.
    protected abstract void AddContent(int planeIndex, Matrix4x4 matrix, Vector2[]? corners);

    private void FinishPlane()
    {
        if (SeparateContent())
        {
            _planes.Add(Matrix);
        }
    }
}
