using System.Collections.Generic;
using System.Numerics;
using HyperText.Painting.Display;

namespace HyperText.Painting.Planes;

// Collects what a painter draws on several planes in the same space. At the end, the planes that are closer to the user cover the others.
internal sealed class PlaneRecorder
{
    private readonly DisplayListBuilder _list;
    private readonly List<RecordedPlane> _planes = [];
    private DisplayListMark _start;

    // From the current plane to that of the container
    public Matrix4x4 Matrix { get; private set; }

    public PlaneRecorder(DisplayListBuilder list, Matrix4x4 matrix)
    {
        _list = list;
        _start = list.Mark();
        Matrix = matrix;
    }

    // Everything that follows is on another plane.
    public void ChangePlane(Matrix4x4 matrix)
    {
        var content = _list.Cut(_start);
        if (!content.Steps.IsEmpty)
        {
            _planes.Add(new RecordedPlane(content, Matrix, _planes.Count));
        }

        Matrix = matrix;
        _start = _list.Mark();
    }

    // Draws all planes. If there are too many, their usual order remains.
    public void Finish(int maximumCount)
    {
        ChangePlane(Matrix4x4.Identity);
        if (_planes.Count < 2 || _planes.Count > maximumCount)
        {
            foreach (var plane in _planes)
            {
                Draw(plane, null);
            }

            return;
        }

        var polygons = new List<PlanePolygon>(_planes.Count);
        foreach (var plane in _planes)
        {
            if (PlanePolygon.Create(plane, DisplayListMeasurer.Measure(plane.Content)) is { } polygon)
            {
                polygons.Add(polygon);
            }
        }

        foreach (var polygon in PlaneTree.Sort(polygons, maximumCount))
        {
            if (!polygon.IsPart)
            {
                Draw(polygon.Plane, null);
            }
            else if (_list.AllowsCopy(polygon.Plane.Content))
            {
                Draw(polygon.Plane, polygon.FindCorners());
            }
        }
    }

    // The corners limit the content to a part of the plane.
    private void Draw(RecordedPlane plane, Vector2[]? corners)
    {
        _list.Save();
        if (corners is not null)
        {
            _list.ClipPolygon(corners, false);
        }

        _list.Transform(PlaneTransform.Flatten(plane.Matrix));
        _list.Add(plane.Content);
        _list.Restore();
    }
}
